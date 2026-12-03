using System;
using System.Drawing;
using System.Windows.Forms;
using BankSprint1;

namespace TASK3_GUI
{
    /// <summary>
    /// Dedicated interface for performing intra-account money transfers for a specific customer.
    /// Inherits visual branding from <see cref="BaseForm"/> and delegates all transfer logic to <see cref="CustomerController"/>.
    /// </summary>
    public class TransferForm : BaseForm
    {
        private readonly CustomerController controller;
        private readonly int customerNumber;

        private Panel grpTransfer = null!;
        private Label lblCustomerBanner = null!;
        private Label lblSource = null!;
        private ComboBox cmbSourceAccount = null!;
        private Label lblSourceBalance = null!;
        private Label lblDestination = null!;
        private ComboBox cmbDestinationAccount = null!;
        private Label lblDestBalance = null!;
        private Label lblAmount = null!;
        private TextBox txtAmount = null!;
        private Label lblStatusFeedback = null!;
        private Button btnExecuteTransfer = null!;
        private Button btnClose = null!;

        /// <summary>
        /// Gets the summary message of the last executed transfer (if any) for logging in the main dashboard.
        /// </summary>
        public string? LastTransferSummary { get; private set; }

        public TransferForm(CustomerController controller, int customerNumber)
        {
            this.controller = controller ?? throw new ArgumentNullException(nameof(controller));
            this.customerNumber = customerNumber;

            InitializeTransferComponents();
            LoadCustomerAccounts();
        }

        private void InitializeTransferComponents()
        {
            this.Text = "KiwiBank - Intra-Account Money Transfer";
            this.HeaderSubtitle = "| Intra-Account Money Transfer";
            this.ClientSize = new Size(580, 500);

            grpTransfer = new Panel
            {
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(20, 82),
                Size = new Size(540, 395)
            };

            var customer = controller.GetCustomerById(customerNumber);
            string roleText = customer != null && customer.IsStaff
                ? "Bank Staff (50% Failed Fee Discount)"
                : "Regular Customer";

            lblCustomerBanner = new Label
            {
                BackColor = BrandTealLight,
                ForeColor = BrandTealDark,
                Font = new Font("Segoe UI Semibold", 10F, FontStyle.Bold),
                Location = new Point(15, 15),
                Size = new Size(488, 34),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0),
                Text = customer != null
                    ? $"Customer #{customer.CustomerNumber}: {customer.Name}  —  {roleText}"
                    : "Customer Not Found"
            };

            lblSource = new Label
            {
                Text = "Source Account (From):",
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                ForeColor = BrandTeal,
                Location = new Point(15, 65),
                AutoSize = true
            };

            cmbSourceAccount = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5F),
                Location = new Point(15, 88),
                Size = new Size(488, 28)
            };
            cmbSourceAccount.SelectedIndexChanged += (s, e) => UpdateBalanceLabels();

            lblSourceBalance = new Label
            {
                Text = "Available Balance: $0.00",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
                ForeColor = Color.DimGray,
                Location = new Point(15, 120),
                Size = new Size(488, 20)
            };

            lblDestination = new Label
            {
                Text = "Destination Account (To):",
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                ForeColor = BrandTeal,
                Location = new Point(15, 148),
                AutoSize = true
            };

            cmbDestinationAccount = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5F),
                Location = new Point(15, 171),
                Size = new Size(488, 28)
            };
            cmbDestinationAccount.SelectedIndexChanged += (s, e) => UpdateBalanceLabels();

            lblDestBalance = new Label
            {
                Text = "Current Balance: $0.00",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
                ForeColor = Color.DimGray,
                Location = new Point(15, 203),
                Size = new Size(488, 20)
            };

            lblAmount = new Label
            {
                Text = "Transfer Amount ($):",
                Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold),
                ForeColor = BrandTeal,
                Location = new Point(15, 232),
                AutoSize = true
            };

            txtAmount = new TextBox
            {
                Font = new Font("Segoe UI", 10.5F),
                Location = new Point(215, 229),
                Size = new Size(160, 28)
            };

            lblStatusFeedback = new Label
            {
                Text = "Select source and destination accounts, then enter an amount.",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.DimGray,
                Location = new Point(15, 268),
                Size = new Size(508, 62)
            };

            btnExecuteTransfer = new Button
            {
                Text = "Execute Transfer",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Location = new Point(15, 340),
                Size = new Size(185, 38)
            };
            StyleActionButton(btnExecuteTransfer, BrandTeal);
            btnExecuteTransfer.Click += BtnExecuteTransfer_Click;

            btnClose = new Button
            {
                Text = "Close",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Location = new Point(403, 340),
                Size = new Size(120, 38)
            };
            StyleActionButton(btnClose, BrandSlate);
            btnClose.Click += (s, e) => this.Close();

            grpTransfer.Controls.AddRange(new Control[]
            {
                lblCustomerBanner,
                lblSource, cmbSourceAccount, lblSourceBalance,
                lblDestination, cmbDestinationAccount, lblDestBalance,
                lblAmount, txtAmount, lblStatusFeedback,
                btnExecuteTransfer, btnClose
            });

            this.Controls.Add(grpTransfer);
        }

        private void LoadCustomerAccounts()
        {
            int prevSource = cmbSourceAccount.SelectedIndex;
            int prevDest = cmbDestinationAccount.SelectedIndex;

            cmbSourceAccount.Items.Clear();
            cmbDestinationAccount.Items.Clear();

            var customer = controller.GetCustomerById(customerNumber);
            if (customer == null) return;

            for (int i = 0; i < customer.Accounts.Count; i++)
            {
                var acc = customer.Accounts[i];
                string itemText = $"[{i + 1}] {acc.AccountName} — Balance: ${acc.Balance:F2}";
                cmbSourceAccount.Items.Add(itemText);
                cmbDestinationAccount.Items.Add(itemText);
            }

            if (customer.Accounts.Count > 0)
            {
                cmbSourceAccount.SelectedIndex = (prevSource >= 0 && prevSource < customer.Accounts.Count) ? prevSource : 0;
            }
            if (customer.Accounts.Count > 1)
            {
                cmbDestinationAccount.SelectedIndex = (prevDest >= 0 && prevDest < customer.Accounts.Count && prevDest != cmbSourceAccount.SelectedIndex)
                    ? prevDest
                    : (cmbSourceAccount.SelectedIndex == 0 ? 1 : 0);
            }
            else if (customer.Accounts.Count == 1)
            {
                cmbDestinationAccount.SelectedIndex = 0;
            }

            UpdateBalanceLabels();
        }

        private void UpdateBalanceLabels()
        {
            var src = controller.GetAccount(customerNumber, cmbSourceAccount.SelectedIndex);
            var dst = controller.GetAccount(customerNumber, cmbDestinationAccount.SelectedIndex);

            lblSourceBalance.Text = src != null
                ? $"Source Balance: ${src.Balance:F2}" + (src is OmniAccount ? " (Includes $500.00 Overdraft Limit)" : string.Empty)
                : "Source Balance: N/A";

            lblDestBalance.Text = dst != null
                ? $"Destination Balance: ${dst.Balance:F2}"
                : "Destination Balance: N/A";
        }

        private void BtnExecuteTransfer_Click(object? sender, EventArgs e)
        {
            if (!double.TryParse(txtAmount.Text, out double amount) || amount <= 0)
            {
                lblStatusFeedback.ForeColor = BrandDanger;
                lblStatusFeedback.Text = "Please enter a valid positive numeric amount.";
                MessageBox.Show("Please enter a valid positive numeric amount.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int sourceIndex = cmbSourceAccount.SelectedIndex;
            int destIndex = cmbDestinationAccount.SelectedIndex;

            bool success = controller.TransferFunds(customerNumber, sourceIndex, destIndex, amount, out string status);

            LastTransferSummary = status;
            LoadCustomerAccounts();

            if (success)
            {
                lblStatusFeedback.ForeColor = BrandTeal;
                lblStatusFeedback.Text = status;
                txtAmount.Clear();
                MessageBox.Show(status, "Transfer Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                lblStatusFeedback.ForeColor = BrandDanger;
                lblStatusFeedback.Text = status;
                MessageBox.Show(status, "Transfer Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
