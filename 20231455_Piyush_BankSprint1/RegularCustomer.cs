using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace BankSprint1
{
    public class RegularCustomer : Customer
    {
        // Constructor using base keyword
        public RegularCustomer(int customerNumber, string name, string contactDetails) 
            : base(customerNumber, name, contactDetails)
        {
        }

        [JsonConstructor]
        public RegularCustomer(int customerNumber, string name, string contactDetails, List<Account>? accounts)
            : base(customerNumber, name, contactDetails, accounts)
        {
        }

        public override double CalculateFee(double baseFee)
        {
            // Regular customers pay the full transaction fee
            return baseFee;
        }
    }
}
