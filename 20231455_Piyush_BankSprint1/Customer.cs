using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BankSprint1
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
    [JsonDerivedType(typeof(RegularCustomer), "regular")]
    [JsonDerivedType(typeof(BankStaff), "staff")]
    public abstract class Customer
    {
        // Private fields for encapsulation
        private int customerNumber;
        private string name;
        private string contactDetails;
        private List<Account> accounts;

        // Public properties
        public int CustomerNumber { get { return customerNumber; } }
        public string Name { get { return name; } set { name = value; } }
        public string ContactDetails { get { return contactDetails; } set { contactDetails = value; } }
        public List<Account> Accounts { get { return accounts; } }

        [JsonIgnore]
        public bool IsStaff { get { return this is BankStaff; } }

        public Customer(int custNum, string custName, string contact)
        {
            customerNumber = custNum;
            name = custName;
            contactDetails = contact;
            
            // Pre-populate the list with one of each type of account
            accounts = new List<Account>
            {
                new EverydayAccount(this, 0),
                new InvestmentAccount(this, 0),
                new OmniAccount(this, 0)
            };
        }

        protected Customer(int custNum, string custName, string contact, List<Account>? existingAccounts)
        {
            customerNumber = custNum;
            name = custName;
            contactDetails = contact;
            accounts = existingAccounts ?? new List<Account>();
            foreach (var acc in accounts)
            {
                acc.SetOwner(this);
            }
        }

        public void AddAccount(Account account)
        {
            if (account == null)
            {
                throw new ArgumentNullException(nameof(account));
            }
            account.SetOwner(this);
            accounts.Add(account);
        }

        // Method to update customer contact details
        public void UpdateDetails(string newName, string newContact)
        {
            name = newName;
            contactDetails = newContact;
        }

        // Abstract method to be overridden by child classes to calculate transaction fees
        public abstract double CalculateFee(double baseFee);

        public override string ToString()
        {
            string type = this is BankStaff ? "Staff" : "Regular";
            return $"[{customerNumber}] {name} ({type})";
        }
    }
}
