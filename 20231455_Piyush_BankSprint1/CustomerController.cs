using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace BankSprint1
{
    /// <summary>
    /// Represents the supported account types that can be dynamically created for a customer at runtime.
    /// </summary>
    public enum AccountType
    {
        /// <summary>Everyday transaction account with no overdraft and no failed transaction fees.</summary>
        Everyday,
        /// <summary>Investment account with 5% variable interest and a $10 base failed transaction fee.</summary>
        Investment,
        /// <summary>Omni account with a $500 overdraft limit, 4% interest above $1,000, and a $10 base failed transaction fee.</summary>
        Omni
    }

    /// <summary>
    /// Controller class in the MVC architecture.
    /// Manages <see cref="Customer"/> models and mediates all data requests, intra-account transfers,
    /// dynamic account creation, and JSON data persistence between the View (Windows Forms / CLI) and the Model layer.
    /// </summary>
    public class CustomerController
    {
        // Encapsulated data store for all customers
        private readonly List<Customer> customers;

        // Default JSON storage path in the application's base directory
        private static readonly string DefaultDataFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bank_data.json");

        // Shared serializer options ensuring human-readable indented JSON output
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true
        };

        /// <summary>
        /// Initializes a new instance of the <see cref="CustomerController"/> class and pre-populates
        /// the system with default seed customers until persistent data is loaded.
        /// </summary>
        public CustomerController()
        {
            customers = new List<Customer>();
            SeedInitialData();
        }

        /// <summary>
        /// Pre-populates the controller with initial sample customers from Sprint 1 when no saved JSON file exists.
        /// </summary>
        private void SeedInitialData()
        {
            AddCustomer("Shahzad Khan", "shahzad@email.com", isStaff: false);
            AddCustomer("Piyush", "piyush@bank.com", isStaff: true);
        }

        #region CRUD Operations

        /// <summary>
        /// CREATE: Adds a new customer (either <see cref="BankStaff"/> or <see cref="RegularCustomer"/>) with an auto-generated ID.
        /// </summary>
        /// <param name="name">The full name of the customer. Cannot be null, empty, or whitespace.</param>
        /// <param name="contactDetails">The email address or phone contact details for the customer.</param>
        /// <param name="isStaff">If <c>true</c>, creates a <see cref="BankStaff"/> instance eligible for the 50% fee discount; otherwise creates a <see cref="RegularCustomer"/>.</param>
        /// <returns>The newly created <see cref="Customer"/> object, pre-populated with one Everyday, one Investment, and one Omni account.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="name"/> is null or whitespace.</exception>
        public Customer AddCustomer(string name, string contactDetails, bool isStaff)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Customer name cannot be empty.", nameof(name));
            }

            int nextId = customers.Count > 0 ? customers.Max(c => c.CustomerNumber) + 1 : 1;
            Customer newCustomer;

            if (isStaff)
            {
                newCustomer = new BankStaff(nextId, name.Trim(), contactDetails?.Trim() ?? string.Empty);
            }
            else
            {
                newCustomer = new RegularCustomer(nextId, name.Trim(), contactDetails?.Trim() ?? string.Empty);
            }

            customers.Add(newCustomer);
            return newCustomer;
        }

        /// <summary>
        /// READ: Retrieves all customers as a read-only list to prevent direct collection manipulation by the View.
        /// </summary>
        /// <returns>An <see cref="IReadOnlyList{Customer}"/> containing all registered customers.</returns>
        public IReadOnlyList<Customer> GetAllCustomers()
        {
            return customers.AsReadOnly();
        }

        /// <summary>
        /// READ: Finds a specific customer by their unique customer number.
        /// </summary>
        /// <param name="customerNumber">The unique integer identifier of the customer.</param>
        /// <returns>The matching <see cref="Customer"/> instance, or <c>null</c> if no customer has that ID.</returns>
        public Customer? GetCustomerById(int customerNumber)
        {
            return customers.FirstOrDefault(c => c.CustomerNumber == customerNumber);
        }

        /// <summary>
        /// UPDATE: Updates the name and contact details of an existing customer.
        /// </summary>
        /// <param name="customerNumber">The unique ID of the customer to update.</param>
        /// <param name="newName">The updated customer name. Cannot be null or whitespace.</param>
        /// <param name="newContactDetails">The updated contact information.</param>
        /// <returns><c>true</c> if the customer was found and updated; otherwise <c>false</c>.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="newName"/> is null or whitespace.</exception>
        public bool UpdateCustomer(int customerNumber, string newName, string newContactDetails)
        {
            if (string.IsNullOrWhiteSpace(newName))
            {
                throw new ArgumentException("Customer name cannot be empty.", nameof(newName));
            }

            Customer? customer = GetCustomerById(customerNumber);
            if (customer != null)
            {
                customer.UpdateDetails(newName.Trim(), newContactDetails?.Trim() ?? string.Empty);
                return true;
            }

            return false;
        }

        /// <summary>
        /// DELETE: Removes a customer from the system by their customer number.
        /// </summary>
        /// <param name="customerNumber">The unique ID of the customer to remove.</param>
        /// <returns><c>true</c> if the customer existed and was removed; otherwise <c>false</c>.</returns>
        public bool DeleteCustomer(int customerNumber)
        {
            Customer? customer = GetCustomerById(customerNumber);
            if (customer != null)
            {
                customers.Remove(customer);
                return true;
            }

            return false;
        }

        #endregion

        #region Account & Transaction Operations

        /// <summary>
        /// Dynamically creates and attaches a new <see cref="Account"/> of the specified <see cref="AccountType"/>
        /// to an existing customer's <see cref="Customer.Accounts"/> collection at runtime.
        /// </summary>
        /// <param name="customerNumber">The unique ID of the customer receiving the new account.</param>
        /// <param name="accountType">The type of account to create (<see cref="AccountType.Everyday"/>, <see cref="AccountType.Investment"/>, or <see cref="AccountType.Omni"/>).</param>
        /// <param name="initialBalance">Optional opening balance (must be zero or positive).</param>
        /// <returns>The newly created <see cref="Account"/> instance.</returns>
        /// <exception cref="ArgumentException">Thrown when the customer does not exist, <paramref name="initialBalance"/> is negative, or <paramref name="accountType"/> is invalid.</exception>
        public Account AddAccount(int customerNumber, AccountType accountType, double initialBalance = 0)
        {
            Customer? customer = GetCustomerById(customerNumber);
            if (customer == null)
            {
                throw new ArgumentException($"Customer #{customerNumber} not found.", nameof(customerNumber));
            }

            if (initialBalance < 0)
            {
                throw new ArgumentException("Initial balance cannot be negative.", nameof(initialBalance));
            }

            Account newAccount = accountType switch
            {
                AccountType.Everyday => new EverydayAccount(customer, initialBalance),
                AccountType.Investment => new InvestmentAccount(customer, initialBalance),
                AccountType.Omni => new OmniAccount(customer, initialBalance),
                _ => throw new ArgumentException("Unsupported account type.", nameof(accountType))
            };

            customer.AddAccount(newAccount);
            return newAccount;
        }

        /// <summary>
        /// Retrieves a specific account for a customer by its zero-based index in <see cref="Customer.Accounts"/>.
        /// </summary>
        /// <param name="customerNumber">The unique ID of the customer.</param>
        /// <param name="accountIndex">The zero-based index of the account.</param>
        /// <returns>The <see cref="Account"/> at the specified index, or <c>null</c> if the customer or index is invalid.</returns>
        public Account? GetAccount(int customerNumber, int accountIndex)
        {
            Customer? customer = GetCustomerById(customerNumber);
            if (customer != null && accountIndex >= 0 && accountIndex < customer.Accounts.Count)
            {
                return customer.Accounts[accountIndex];
            }
            return null;
        }

        /// <summary>
        /// Performs a deposit onto a customer's specific account with graceful exception handling.
        /// </summary>
        /// <param name="customerNumber">The unique ID of the customer.</param>
        /// <param name="accountIndex">The zero-based index of the target account.</param>
        /// <param name="amount">The positive monetary amount to deposit.</param>
        /// <param name="status">Outputs the resulting transaction status or error message.</param>
        /// <returns><c>true</c> if the deposit succeeded; otherwise <c>false</c>.</returns>
        public bool Deposit(int customerNumber, int accountIndex, double amount, out string status)
        {
            Account? acc = GetAccount(customerNumber, accountIndex);
            if (acc != null)
            {
                try
                {
                    acc.Deposit(amount);
                    status = acc.LastTransactionStatus;
                    return true;
                }
                catch (BankingException ex)
                {
                    status = ex.Message;
                    return false;
                }
            }

            status = "Error: Customer or account not found.";
            return false;
        }

        /// <summary>
        /// Performs a withdrawal from a customer's specific account with graceful exception handling.
        /// </summary>
        /// <param name="customerNumber">The unique ID of the customer.</param>
        /// <param name="accountIndex">The zero-based index of the target account.</param>
        /// <param name="amount">The positive monetary amount to withdraw.</param>
        /// <param name="status">Outputs the resulting transaction status or error message (including any failed transaction fee details).</param>
        /// <returns><c>true</c> if the withdrawal succeeded; otherwise <c>false</c>.</returns>
        public bool Withdraw(int customerNumber, int accountIndex, double amount, out string status)
        {
            Account? acc = GetAccount(customerNumber, accountIndex);
            if (acc != null)
            {
                try
                {
                    acc.Withdraw(amount);
                    status = acc.LastTransactionStatus;
                    return true;
                }
                catch (BankingException ex)
                {
                    status = ex.Message;
                    return false;
                }
            }

            status = "Error: Customer or account not found.";
            return false;
        }

        /// <summary>
        /// Executes an intra-account money transfer between two accounts owned by the same customer.
        /// </summary>
        /// <param name="customerNumber">The unique ID of the customer owning both accounts.</param>
        /// <param name="sourceAccountIndex">The zero-based index of the source account to debit.</param>
        /// <param name="destinationAccountIndex">The zero-based index of the destination account to credit.</param>
        /// <param name="amount">The positive monetary amount to transfer.</param>
        /// <param name="status">Outputs a descriptive confirmation message on success, or an informative error/fee message on failure.</param>
        /// <returns><c>true</c> if the transfer succeeded; <c>false</c> if validation failed or a <see cref="BankingException"/> occurred.</returns>
        /// <remarks>
        /// Internal logic:
        /// 1. Validates that the customer exists, both account indices are valid, and source differs from destination.
        /// 2. Validates that <paramref name="amount"/> is strictly greater than zero.
        /// 3. Invokes <see cref="Account.Withdraw(double)"/> on the source account, which enforces overdraft limits and applies
        ///    any failed transaction fees (with the 50% <see cref="BankStaff"/> discount where applicable).
        /// 4. Only if the withdrawal succeeds without exception does it invoke <see cref="Account.Deposit(double)"/> on the destination account.
        /// </remarks>
        public bool TransferFunds(int customerNumber, int sourceAccountIndex, int destinationAccountIndex, double amount, out string status)
        {
            Customer? customer = GetCustomerById(customerNumber);
            if (customer == null)
            {
                status = "Error: Customer not found.";
                return false;
            }

            if (sourceAccountIndex < 0 || sourceAccountIndex >= customer.Accounts.Count ||
                destinationAccountIndex < 0 || destinationAccountIndex >= customer.Accounts.Count)
            {
                status = "Error: Invalid source or destination account selection.";
                return false;
            }

            if (sourceAccountIndex == destinationAccountIndex)
            {
                status = "Error: Source and destination accounts must be different.";
                return false;
            }

            if (amount <= 0)
            {
                status = "Error: Transfer amount must be greater than zero.";
                return false;
            }

            Account sourceAccount = customer.Accounts[sourceAccountIndex];
            Account destinationAccount = customer.Accounts[destinationAccountIndex];

            try
            {
                // Debit source first; throws InsufficientFundsException or OverdraftLimitExceededException on failure
                sourceAccount.Withdraw(amount);
                // Credit destination only after successful withdrawal
                destinationAccount.Deposit(amount);

                status = $"Transfer Successful: ${amount:F2} transferred from {sourceAccount.AccountName} to {destinationAccount.AccountName}.";
                return true;
            }
            catch (BankingException ex)
            {
                // Withdrawal failed (and may have charged a staff-discounted or full fee on sourceAccount)
                status = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Triggers interest calculation for a customer's specific account.
        /// </summary>
        /// <param name="customerNumber">The unique ID of the customer.</param>
        /// <param name="accountIndex">The zero-based index of the target account.</param>
        /// <param name="status">Outputs the resulting interest calculation status.</param>
        /// <returns><c>true</c> if the customer and account were found; otherwise <c>false</c>.</returns>
        public bool CalculateInterest(int customerNumber, int accountIndex, out string status)
        {
            Account? acc = GetAccount(customerNumber, accountIndex);
            if (acc != null)
            {
                acc.CalculateInterest();
                status = acc.LastTransactionStatus;
                return true;
            }

            status = "Error: Customer or account not found.";
            return false;
        }

        #endregion

        #region Data Persistence (JSON Serialization)

        /// <summary>
        /// Serializes the entire <see cref="Customer"/> and polymorphic <see cref="Account"/> state to a local JSON file.
        /// </summary>
        /// <param name="filePath">Optional custom file path. When <c>null</c>, uses the default <c>bank_data.json</c> path in the application directory.</param>
        /// <remarks>
        /// Uses <see cref="JsonSerializer"/> with <c>[JsonDerivedType]</c> discriminators on <see cref="Customer"/> and <see cref="Account"/>
        /// to preserve derived runtime types (<see cref="RegularCustomer"/>, <see cref="BankStaff"/>, <see cref="EverydayAccount"/>,
        /// <see cref="InvestmentAccount"/>, and <see cref="OmniAccount"/>).
        /// </remarks>
        public void Save(string? filePath = null)
        {
            string targetPath = string.IsNullOrWhiteSpace(filePath) ? DefaultDataFilePath : filePath;
            string? directory = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(customers, JsonOptions);
            File.WriteAllText(targetPath, json);
        }

        /// <summary>
        /// Loads the persisted <see cref="Customer"/> and <see cref="Account"/> state from a local JSON file.
        /// </summary>
        /// <param name="filePath">Optional custom file path. When <c>null</c>, uses the default <c>bank_data.json</c> path in the application directory.</param>
        /// <returns><c>true</c> if a saved JSON file existed and was loaded; <c>false</c> if no file existed and seed data was retained.</returns>
        /// <remarks>
        /// After deserialization, restores the <see cref="Account.AccountOwner"/> reference on every loaded account
        /// so that owner-dependent fee discounts (<see cref="Customer.CalculateFee"/>) continue to function accurately.
        /// </remarks>
        public bool Load(string? filePath = null)
        {
            string targetPath = string.IsNullOrWhiteSpace(filePath) ? DefaultDataFilePath : filePath;
            if (!File.Exists(targetPath))
            {
                return false;
            }

            string json = File.ReadAllText(targetPath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            List<Customer>? loadedCustomers = JsonSerializer.Deserialize<List<Customer>>(json, JsonOptions);
            if (loadedCustomers == null)
            {
                return false;
            }

            customers.Clear();
            foreach (Customer customer in loadedCustomers)
            {
                foreach (Account account in customer.Accounts)
                {
                    account.SetOwner(customer);
                }
                customers.Add(customer);
            }

            return true;
        }

        #endregion
    }
}
