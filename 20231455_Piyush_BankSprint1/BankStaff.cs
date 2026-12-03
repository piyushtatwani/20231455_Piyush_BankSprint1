using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BankSprint1
{
    public class BankStaff : Customer
    {
        // Constructor using base keyword
        public BankStaff(int customerNumber, string name, string contactDetails) 
            : base(customerNumber, name, contactDetails)
        {
        }

        [JsonConstructor]
        public BankStaff(int customerNumber, string name, string contactDetails, List<Account>? accounts)
            : base(customerNumber, name, contactDetails, accounts)
        {
        }

        public override double CalculateFee(double baseFee)
        {
            // Bank staff receive a 50% discount on transaction fees
            return baseFee * 0.5;
        }
    }
}
