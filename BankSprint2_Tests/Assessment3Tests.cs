using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using BankSprint1;

namespace BankSprint2_Tests
{
    [TestClass]
    public class Assessment3Tests
    {
        #region 1. Intra-Account Transfer Tests (Gherkin Scenario Outlines)

        [DataTestMethod]
        [DataRow(0, 1, 500.0, 200.0, 300.0, 200.0, DisplayName = "Everyday to Investment Transfer")]
        [DataRow(1, 2, 1000.0, 400.0, 600.0, 400.0, DisplayName = "Investment to Omni Transfer")]
        [DataRow(2, 0, 100.0, 350.0, -250.0, 350.0, DisplayName = "Omni (using Overdraft) to Everyday Transfer")]
        public void TransferFunds_ValidAmount_UpdatesSourceAndDestinationBalances(
            int sourceIndex, int destIndex, double initialSourceBalance, double transferAmount,
            double expectedSourceBalance, double expectedDestBalance)
        {
            // Arrange
            var controller = new CustomerController();
            var customer = controller.AddCustomer("Test User", "test@kiwibank.co.nz", isStaff: false);
            controller.Deposit(customer.CustomerNumber, sourceIndex, initialSourceBalance, out _);

            // Act
            bool result = controller.TransferFunds(customer.CustomerNumber, sourceIndex, destIndex, transferAmount, out string status);

            // Assert
            Assert.IsTrue(result, $"Expected transfer to succeed. Status: {status}");
            Assert.AreEqual(expectedSourceBalance, customer.Accounts[sourceIndex].Balance, 0.001);
            Assert.AreEqual(expectedDestBalance, customer.Accounts[destIndex].Balance, 0.001);
        }

        [DataTestMethod]
        [DataRow(false, 100.0, 150.0, 90.0, DisplayName = "Regular Customer Investment Failed Transfer ($10 Fee)")]
        [DataRow(true, 100.0, 150.0, 95.0, DisplayName = "Bank Staff Investment Failed Transfer ($5 Fee - 50% Discount)")]
        public void TransferFunds_InvestmentInsufficientFunds_ChargesCorrectStaffOrRegularFee(
            bool isStaff, double initialBalance, double attemptedAmount, double expectedBalanceAfterFee)
        {
            // Arrange
            var controller = new CustomerController();
            var customer = controller.AddCustomer("Fee Tester", "fee@kiwibank.co.nz", isStaff);
            controller.Deposit(customer.CustomerNumber, 1, initialBalance, out _); // Investment = index 1

            // Act
            bool result = controller.TransferFunds(customer.CustomerNumber, 1, 0, attemptedAmount, out string status);

            // Assert
            Assert.IsFalse(result, "Transfer exceeding Investment balance must fail.");
            Assert.AreEqual(expectedBalanceAfterFee, customer.Accounts[1].Balance, 0.001);
            Assert.AreEqual(0.0, customer.Accounts[0].Balance, 0.001, "Destination account must not be credited on failure.");
            Assert.IsTrue(status.Contains("Insufficient funds"), $"Unexpected status: {status}");
        }

        [DataTestMethod]
        [DataRow(false, 100.0, 650.0, 90.0, DisplayName = "Regular Customer Omni Overdraft Exceeded ($10 Fee)")]
        [DataRow(true, 100.0, 650.0, 95.0, DisplayName = "Bank Staff Omni Overdraft Exceeded ($5 Fee - 50% Discount)")]
        public void TransferFunds_OmniOverdraftExceeded_ChargesCorrectStaffOrRegularFee(
            bool isStaff, double initialBalance, double attemptedAmount, double expectedBalanceAfterFee)
        {
            // Arrange
            var controller = new CustomerController();
            var customer = controller.AddCustomer("Omni Tester", "omni@kiwibank.co.nz", isStaff);
            controller.Deposit(customer.CustomerNumber, 2, initialBalance, out _); // Omni = index 2 ($500 overdraft -> max $600)

            // Act
            bool result = controller.TransferFunds(customer.CustomerNumber, 2, 0, attemptedAmount, out string status);

            // Assert
            Assert.IsFalse(result, "Transfer exceeding Omni balance + $500 overdraft must fail.");
            Assert.AreEqual(expectedBalanceAfterFee, customer.Accounts[2].Balance, 0.001);
            Assert.AreEqual(0.0, customer.Accounts[0].Balance, 0.001);
            Assert.IsTrue(status.Contains("Overdraft limit exceeded"), $"Unexpected status: {status}");
        }

        [TestMethod]
        public void TransferFunds_SameAccountOrInvalidAmount_ReturnsFalseWithoutMutatingBalances()
        {
            // Arrange
            var controller = new CustomerController();
            var customer = controller.AddCustomer("Edge Case", "edge@kiwibank.co.nz", isStaff: false);
            controller.Deposit(customer.CustomerNumber, 0, 200.0, out _);

            // Act & Assert: Same account
            bool sameAccResult = controller.TransferFunds(customer.CustomerNumber, 0, 0, 50.0, out string sameStatus);
            Assert.IsFalse(sameAccResult);
            Assert.IsTrue(sameStatus.Contains("different"));

            // Act & Assert: Non-positive amount
            bool zeroResult = controller.TransferFunds(customer.CustomerNumber, 0, 1, 0.0, out string zeroStatus);
            Assert.IsFalse(zeroResult);
            Assert.AreEqual(200.0, customer.Accounts[0].Balance, 0.001);
        }

        #endregion

        #region 2. Architectural Evolution (1:N Dynamic Account Creation)

        [TestMethod]
        public void AddAccount_DynamicallyAddsMultipleAccountsOfSameType_PreservesOneToManyRelationship()
        {
            // Arrange
            var controller = new CustomerController();
            var customer = controller.AddCustomer("Multi Account User", "multi@kiwibank.co.nz", isStaff: false);
            int initialCount = customer.Accounts.Count; // 3 default accounts

            // Act: Add a 4th (Everyday) and 5th (Investment) account dynamically at runtime
            Account extraEveryday = controller.AddAccount(customer.CustomerNumber, AccountType.Everyday, 250.0);
            Account extraInvestment = controller.AddAccount(customer.CustomerNumber, AccountType.Investment, 1000.0);

            // Assert
            Assert.AreEqual(initialCount + 2, customer.Accounts.Count);
            Assert.IsInstanceOfType(extraEveryday, typeof(EverydayAccount));
            Assert.IsInstanceOfType(extraInvestment, typeof(InvestmentAccount));
            Assert.AreEqual(250.0, customer.Accounts[3].Balance, 0.001);
            Assert.AreEqual(1000.0, customer.Accounts[4].Balance, 0.001);

            // Verify transfer into dynamically added 4th account works
            bool transferred = controller.TransferFunds(customer.CustomerNumber, 4, 3, 200.0, out _);
            Assert.IsTrue(transferred);
            Assert.AreEqual(450.0, customer.Accounts[3].Balance, 0.001);
            Assert.AreEqual(800.0, customer.Accounts[4].Balance, 0.001);
        }

        #endregion

        #region 3. JSON Data Persistence (Polymorphic Save & Load)

        [TestMethod]
        public void SaveAndLoad_PreservesPolymorphicCustomerAndAccountTypesAndOwnerLinks()
        {
            string tempJsonPath = Path.Combine(Path.GetTempPath(), $"kiwibank_test_{Guid.NewGuid():N}.json");

            try
            {
                // Arrange: Create controller, add a BankStaff with a 4th account, deposit funds
                var saveController = new CustomerController();
                var staff = saveController.AddCustomer("Staff Persist", "staff@kiwibank.co.nz", isStaff: true);
                saveController.Deposit(staff.CustomerNumber, 0, 750.0, out _);
                saveController.Deposit(staff.CustomerNumber, 1, 100.0, out _);
                saveController.AddAccount(staff.CustomerNumber, AccountType.Omni, 300.0);

                // Act: Save to JSON
                saveController.Save(tempJsonPath);
                Assert.IsTrue(File.Exists(tempJsonPath), "JSON persistence file must be created.");

                // Load into a brand-new Controller instance
                var loadController = new CustomerController();
                bool loaded = loadController.Load(tempJsonPath);

                // Assert
                Assert.IsTrue(loaded, "Load() should return true when JSON file exists.");
                var reloadedStaff = loadController.GetCustomerById(staff.CustomerNumber);
                Assert.IsNotNull(reloadedStaff);
                Assert.IsInstanceOfType(reloadedStaff, typeof(BankStaff));
                Assert.IsTrue(reloadedStaff.IsStaff);
                Assert.AreEqual(4, reloadedStaff.Accounts.Count, "All 4 accounts (including dynamic 4th account) must be restored.");
                Assert.IsInstanceOfType(reloadedStaff.Accounts[0], typeof(EverydayAccount));
                Assert.IsInstanceOfType(reloadedStaff.Accounts[1], typeof(InvestmentAccount));
                Assert.IsInstanceOfType(reloadedStaff.Accounts[2], typeof(OmniAccount));
                Assert.IsInstanceOfType(reloadedStaff.Accounts[3], typeof(OmniAccount));
                Assert.AreEqual(750.0, reloadedStaff.Accounts[0].Balance, 0.001);
                Assert.AreEqual(300.0, reloadedStaff.Accounts[3].Balance, 0.001);

                // Critical check: AccountOwner must be re-linked so Staff 50% fee discount still works after Load()
                bool failedTransfer = loadController.TransferFunds(reloadedStaff.CustomerNumber, 1, 0, 500.0, out _);
                Assert.IsFalse(failedTransfer);
                Assert.AreEqual(95.0, reloadedStaff.Accounts[1].Balance, 0.001, "Staff 50% discount ($5 fee) must still apply after JSON reload.");
            }
            finally
            {
                if (File.Exists(tempJsonPath))
                {
                    File.Delete(tempJsonPath);
                }
            }
        }

        #endregion
    }
}
