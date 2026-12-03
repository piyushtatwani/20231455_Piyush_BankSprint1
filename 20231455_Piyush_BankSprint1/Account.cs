using System;
using System.Text.Json.Serialization;

namespace BankSprint1
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
    [JsonDerivedType(typeof(EverydayAccount), "everyday")]
    [JsonDerivedType(typeof(InvestmentAccount), "investment")]
    [JsonDerivedType(typeof(OmniAccount), "omni")]
    public abstract class Account
    {
        // Protected fields accessible by child classes
        protected double balance;
        protected string accountName;
        protected string lastTransactionStatus;

        // Private field for encapsulation, accessible via public property
        private Customer? accountOwner;

        // Public properties for external access
        public double Balance { get { return balance; } protected set { balance = value; } }
        public string AccountName { get { return accountName; } protected set { accountName = value; } }
        public string LastTransactionStatus { get { return lastTransactionStatus; } protected set { lastTransactionStatus = value; } }

        [JsonIgnore]
        public Customer AccountOwner { get { return accountOwner!; } }

        public Account(Customer owner, string accName, double initialBalance)
        {
            accountOwner = owner;
            accountName = accName;
            balance = initialBalance;
            lastTransactionStatus = "Account Created";
        }

        protected Account(string accName, double balance, string lastTransactionStatus)
        {
            accountOwner = null;
            accountName = accName;
            this.balance = balance;
            this.lastTransactionStatus = lastTransactionStatus;
        }

        internal void SetOwner(Customer owner)
        {
            accountOwner = owner;
        }

        public virtual void Deposit(double amount)
        {
            if (amount > 0)
            {
                balance += amount;
                lastTransactionStatus = "Deposit Successful";
            }
            else
            {
                lastTransactionStatus = "Invalid Deposit Amount: Deposit must be greater than zero.";
                throw new BankingException(lastTransactionStatus, accountName, BankingErrorType.InvalidAmount);
            }
        }

        // Abstract method forces child classes to implement specific logic
        public abstract void Withdraw(double amount);
        
        public virtual void CalculateInterest() 
        {
            // By default, no interest calculation
        }

        public string GetAccountInfo()
        {
            return $"Account Name: {accountName}, Balance: ${balance:F2}, Last Status: {lastTransactionStatus}";
        }
    }
}
