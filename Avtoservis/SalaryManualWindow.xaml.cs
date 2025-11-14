using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Avtoservis
{
    public partial class SalaryManualWindow : Window
    {
        private string period;

        private decimal currentStavka = 0;

        public SalaryManualWindow()
        {
            InitializeComponent();
            LoadEmployees();
            LoadMonths();
            LoadYears();
        }

        private void LoadEmployees()
        {
            var list = App.Context.AVTO_Sotrudnik
                .Select(s => new
                {
                    s.ID_Sotrudnik,
                    FullName = s.Familiya + " " + s.Imya,
                    s.Stavka_v_chas
                })
                .ToList();

            cmbEmployee.ItemsSource = list;
            cmbEmployee.DisplayMemberPath = "FullName";
            cmbEmployee.SelectedValuePath = "ID_Sotrudnik";
            cmbEmployee.SelectionChanged += CmbEmployee_SelectionChanged;
        }

        private void LoadMonths() =>
            cmbMonth.ItemsSource = new string[]
            {
                "Январь","Февраль","Март","Апрель","Май","Июнь",
                "Июль","Август","Сентябрь","Октябрь","Ноябрь","Декабрь"
            };

        private void LoadYears()
        {
            var years = Enumerable.Range(DateTime.Now.Year - 5, 10).ToList();
            cmbYear.ItemsSource = years;
            cmbYear.SelectedItem = DateTime.Now.Year;
        }

        private void CmbEmployee_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var emp = cmbEmployee.SelectedItem;
            if (emp == null) return;

            var prop = emp.GetType().GetProperty("Stavka_v_chas");
            if (prop != null)
            {
                currentStavka = Convert.ToDecimal(prop.GetValue(emp) ?? 0);
                txtStavka.Text = currentStavka.ToString("0.00");
            }
        }

        private void RecalculateSumma(object sender, TextChangedEventArgs e)
        {
            if (decimal.TryParse(txtStavka.Text, out decimal stavka) &&
                int.TryParse(txtChasy.Text, out int chasy) &&
                decimal.TryParse(txtPremiya.Text, out decimal premia))
            {
                txtSumma.Text = (stavka * chasy + premia).ToString("0.00");
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (cmbEmployee.SelectedValue == null)
                    throw new Exception("Выберите сотрудника.");
                if (cmbMonth.SelectedItem == null)
                    throw new Exception("Выберите месяц.");
                if (cmbYear.SelectedItem == null)
                    throw new Exception("Выберите год.");

                int idSotr = (int)cmbEmployee.SelectedValue;
                var sotr = App.Context.AVTO_Sotrudnik.First(x => x.ID_Sotrudnik == idSotr);

                period = $"{cmbMonth.SelectedItem} {cmbYear.SelectedItem}";

                if (!int.TryParse(txtChasy.Text, out int chasy))
                    throw new Exception("Неверное количество часов.");
                if (!decimal.TryParse(txtPremiya.Text, out decimal premia))
                    throw new Exception("Неверная премия.");
                if (!decimal.TryParse(txtSumma.Text, out decimal summa))
                    summa = (currentStavka * chasy + premia);

                var salary = new AVTO_Zarplata
                {
                    Sotrudnik = sotr.ID_Sotrudnik,
                    Period = period,
                    Chasi_raboti = chasy,
                    Premiya = premia,
                    Summa = summa
                };

                App.Context.AVTO_Zarplata.Add(salary);
                App.Context.SaveChanges();
                MessageBox.Show("Запись добавлена!");
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => Close();
    }
}