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
    public partial class SalaryCalcWindow : Window
    {
        private AVTO_Sotrudnik selected;
        private decimal stavka;
        private int chasy;
        private int raboty;
        private decimal premia;
        private decimal itogo;
        private string period;

        public SalaryCalcWindow()
        {
            InitializeComponent();
            LoadEmployees();
            LoadMonths();
            LoadYears(); 
        }

        private void LoadEmployees()
        {
            cmbEmployee.ItemsSource = App.Context.AVTO_Sotrudnik
                .OrderBy(s => s.Familiya)
                .ToList();
            cmbEmployee.DisplayMemberPath = "Familiya";
            cmbEmployee.SelectedValuePath = "ID_Sotrudnik";
        }

        private void LoadMonths()
        {
            cmbMonth.ItemsSource = new string[]
            {
                "Январь","Февраль","Март","Апрель","Май","Июнь",
                "Июль","Август","Сентябрь","Октябрь","Ноябрь","Декабрь"
            };
        }

        private void LoadYears()
        {
            var years = Enumerable.Range(DateTime.Now.Year - 5, 10).ToList();
            cmbYear.ItemsSource = years;
            cmbYear.SelectedItem = DateTime.Now.Year;
        }

        private void BtnCalc_Click(object sender, RoutedEventArgs e)
        {
            if (cmbEmployee.SelectedValue == null || cmbMonth.SelectedItem == null || cmbYear.SelectedItem == null)
            {
                MessageBox.Show("Выберите сотрудника, месяц и год!");
                return;
            }

            int id = (int)cmbEmployee.SelectedValue;
            selected = App.Context.AVTO_Sotrudnik.First(s => s.ID_Sotrudnik == id);
            stavka = selected.Stavka_v_chas ?? 0;
            int month = cmbMonth.SelectedIndex + 1;
            int year = (int)cmbYear.SelectedItem;
            period = $"{cmbMonth.SelectedItem} {year}";

            chasy = App.Context.AVTO_Graphik_raboti
                .Where(g => g.Sotrudnik == id && g.Data.Month == month && g.Data.Year == year)
                .Sum(g => (int?)g.Chasi_raboti) ?? 0;

            raboty = App.Context.AVTO_Vipolnyaemaya_rabota
                .Count(w => w.Status == "Выполнено"
                            && w.AVTO_Zapis.ID_Sotrudnik == id
                            && w.AVTO_Zapis.Data_vremya.Month == month
                            && w.AVTO_Zapis.Data_vremya.Year == year);

            premia = raboty * 200m;
            itogo = stavka * chasy + premia;

            txtResult.Text =
                $"Сотрудник: {selected.Familiya} {selected.Imya}\n" +
                $"Период: {period}\n" +
                $"Ставка: {stavka} руб/час\n" +
                $"Часы: {chasy}\n" +
                $"Работ выполнено: {raboty}\n" +
                $"Премия: {premia} руб.\n" +
                $"——————————————\n" +
                $"ИТОГО: {itogo} руб.";
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (selected == null)
            {
                MessageBox.Show("Сначала рассчитайте зарплату!");
                return;
            }

            try
            {
                var salary = new AVTO_Zarplata
                {
                    Sotrudnik = selected.ID_Sotrudnik,
                    Period = period,
                    Chasi_raboti = chasy,
                    Premiya = premia,
                    Summa = itogo 
                };

                App.Context.AVTO_Zarplata.Add(salary);
                App.Context.SaveChanges();

                MessageBox.Show("Зарплата сохранена!");
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении: " + ex.Message);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => Close();
    }
}