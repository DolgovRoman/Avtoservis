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

    public partial class Buhgalter : Window
    {
        private List<EmployeeView> _employees = new List<EmployeeView>();
        private List<WorkHistoryView> _workItems = new List<WorkHistoryView>();
        private List<ScheduleView> _scheduleItems = new List<ScheduleView>();
        private List<SalaryView> _salaryItems = new List<SalaryView>();

        public Buhgalter()
        {
            InitializeComponent();
            LoadData();
        }

        private void LoadData()
        {
            _employees = App.Context.AVTO_Sotrudnik
                .Select(s => new EmployeeView
                {
                    ID_Sotrudnik = s.ID_Sotrudnik,
                    Familiya = s.Familiya,
                    Imya = s.Imya,
                    DoljnostName = s.AVTO_Dolznost.Naimenovanie,
                    Kvalifikaciya = s.Kvalifikaciya,
                    Stavka_v_chas = s.Stavka_v_chas
                })
                .OrderBy(s => s.Familiya)
                .ToList();

            RefreshEmployeePositions();
            ApplyEmployeeFilter();

            _workItems = App.Context.AVTO_Vipolnyaemaya_rabota
                .Select(w => new WorkHistoryView
                {
                    Mechanic = w.AVTO_Zapis.AVTO_Sotrudnik.Familiya + " " + w.AVTO_Zapis.AVTO_Sotrudnik.Imya,
                    Usluga = w.AVTO_Zapis.AVTO_Usluga.Nazvanie,
                    DataVremya = w.AVTO_Zapis.Data_vremya,
                    Status = w.Status
                })
                .OrderByDescending(w => w.DataVremya)
                .ToList();

            ApplyWorkFilter();

            _scheduleItems = App.Context.AVTO_Graphik_raboti
                .Select(g => new ScheduleView
                {
                    Sotrudnik = g.AVTO_Sotrudnik.Familiya + " " + g.AVTO_Sotrudnik.Imya,
                    Data = g.Data,
                    Chasi_raboti = g.Chasi_raboti
                })
                .OrderBy(g => g.Data)
                .ToList();

            ApplyScheduleFilter();

            _salaryItems = (from z in App.Context.AVTO_Zarplata
                            join s in App.Context.AVTO_Sotrudnik on z.Sotrudnik equals s.ID_Sotrudnik
                            select new SalaryView
                            {
                                ID_zarplata = z.ID_zarplata,
                                Employee = s.Familiya + " " + s.Imya,
                                Stavka_v_chas = s.Stavka_v_chas,
                                Chasi_raboti = z.Chasi_raboti,
                                Premiya = z.Premiya,
                                Period = z.Period,
                                Summa = z.Summa
                            })
                            .OrderBy(x => x.Employee)
                            .ToList();

            RefreshSalaryPeriods();
            ApplySalaryFilter();
        }

        private void BuhEmployeeSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyEmployeeFilter();

        private void BuhEmployeePosition_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyEmployeeFilter();

        private void BuhWorkSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyWorkFilter();

        private void BuhWorkStatus_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyWorkFilter();

        private void BuhScheduleSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyScheduleFilter();

        private void BuhScheduleDate_Changed(object sender, SelectionChangedEventArgs e) => ApplyScheduleFilter();

        private void BuhSalarySearch_TextChanged(object sender, TextChangedEventArgs e) => ApplySalaryFilter();

        private void BuhSalaryPeriod_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplySalaryFilter();

        private void BtnResetBuhEmployeeFilter_Click(object sender, RoutedEventArgs e)
        {
            txtBuhEmployeeSearch.Clear();
            if (cmbBuhEmployeePosition != null && cmbBuhEmployeePosition.Items.Count > 0)
                cmbBuhEmployeePosition.SelectedIndex = 0;
        }

        private void BtnResetBuhWorkFilter_Click(object sender, RoutedEventArgs e)
        {
            txtBuhWorkSearch.Clear();
            if (cmbBuhWorkStatus != null)
                cmbBuhWorkStatus.SelectedIndex = 0;
        }

        private void BtnResetBuhScheduleFilter_Click(object sender, RoutedEventArgs e)
        {
            txtBuhScheduleSearch.Clear();
            if (dpBuhScheduleDate != null)
                dpBuhScheduleDate.SelectedDate = null;
        }

        private void BtnResetBuhSalaryFilter_Click(object sender, RoutedEventArgs e)
        {
            txtBuhSalarySearch.Clear();
            if (cmbBuhSalaryPeriod != null && cmbBuhSalaryPeriod.Items.Count > 0)
                cmbBuhSalaryPeriod.SelectedIndex = 0;
        }

        private void RefreshEmployeePositions()
        {
            if (cmbBuhEmployeePosition == null)
                return;

            var previous = GetComboText(cmbBuhEmployeePosition);
            var items = new List<string> { "Все должности" };
            items.AddRange(_employees.Select(e => e.DoljnostName).Distinct().OrderBy(x => x));

            cmbBuhEmployeePosition.ItemsSource = items;

            if (!string.IsNullOrEmpty(previous) && items.Contains(previous))
                cmbBuhEmployeePosition.SelectedItem = previous;
            else
                cmbBuhEmployeePosition.SelectedIndex = 0;
        }

        private void RefreshSalaryPeriods()
        {
            if (cmbBuhSalaryPeriod == null)
                return;

            var previous = GetComboText(cmbBuhSalaryPeriod);
            var items = new List<string> { "Все периоды" };
            items.AddRange(_salaryItems.Select(s => s.Period).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().OrderBy(x => x));

            cmbBuhSalaryPeriod.ItemsSource = items;

            if (!string.IsNullOrEmpty(previous) && items.Contains(previous))
                cmbBuhSalaryPeriod.SelectedItem = previous;
            else
                cmbBuhSalaryPeriod.SelectedIndex = 0;
        }

        private void ApplyEmployeeFilter()
        {
            if (dgEmployees == null)
                return;

            IEnumerable<EmployeeView> query = _employees;

            var search = txtBuhEmployeeSearch?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                search = search.ToLower();
                query = query.Where(e =>
                    (!string.IsNullOrEmpty(e.Familiya) && e.Familiya.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(e.Imya) && e.Imya.ToLower().Contains(search)));
            }

            var position = GetComboText(cmbBuhEmployeePosition);
            if (!string.IsNullOrEmpty(position) && position != "Все должности")
                query = query.Where(e => e.DoljnostName == position);

            dgEmployees.ItemsSource = query.ToList();
        }

        private void ApplyWorkFilter()
        {
            if (dgWorks == null)
                return;

            IEnumerable<WorkHistoryView> query = _workItems;

            var search = txtBuhWorkSearch?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                search = search.ToLower();
                query = query.Where(w =>
                    (!string.IsNullOrEmpty(w.Mechanic) && w.Mechanic.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(w.Usluga) && w.Usluga.ToLower().Contains(search)));
            }

            var status = GetComboText(cmbBuhWorkStatus);
            if (!string.IsNullOrEmpty(status) && status != "Все статусы")
                query = query.Where(w => string.Equals(w.Status, status, StringComparison.OrdinalIgnoreCase));

            dgWorks.ItemsSource = query.ToList();
        }

        private void ApplyScheduleFilter()
        {
            if (dgSchedule == null)
                return;

            IEnumerable<ScheduleView> query = _scheduleItems;

            var search = txtBuhScheduleSearch?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                search = search.ToLower();
                query = query.Where(s =>
                    !string.IsNullOrEmpty(s.Sotrudnik) && s.Sotrudnik.ToLower().Contains(search));
            }

            if (dpBuhScheduleDate?.SelectedDate != null)
            {
                var date = dpBuhScheduleDate.SelectedDate.Value.Date;
                query = query.Where(s => s.Data.HasValue && s.Data.Value.Date == date);
            }

            dgSchedule.ItemsSource = query.ToList();
        }

        private void ApplySalaryFilter()
        {
            if (dgSalary == null)
                return;

            IEnumerable<SalaryView> query = _salaryItems;

            var search = txtBuhSalarySearch?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                search = search.ToLower();
                query = query.Where(s =>
                    (!string.IsNullOrEmpty(s.Employee) && s.Employee.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(s.Period) && s.Period.ToLower().Contains(search)));
            }

            var period = GetComboText(cmbBuhSalaryPeriod);
            if (!string.IsNullOrEmpty(period) && period != "Все периоды")
                query = query.Where(s => string.Equals(s.Period, period, StringComparison.OrdinalIgnoreCase));

            dgSalary.ItemsSource = query.ToList();
        }

        private string GetComboText(ComboBox combo)
        {
            if (combo == null)
                return null;

            if (combo.SelectedItem is ComboBoxItem cbi)
                return cbi.Content?.ToString();

            return combo.SelectedItem?.ToString();
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            new MainWindow().Show();
            Close();
        }

        private void BtnSaveSalary_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                App.Context.SaveChanges();
                MessageBox.Show("Изменения сохранены!");
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении: " + ex.Message);
            }
        }

        private void BtnDeleteSalary_Click(object sender, RoutedEventArgs e)
        {
            dynamic sel = dgSalary.SelectedItem;
            if (sel == null)
            {
                MessageBox.Show("Выберите запись для удаления.");
                return;
            }

            int id = sel.ID_zarplata;
            var salary = App.Context.AVTO_Zarplata.FirstOrDefault(z => z.ID_zarplata == id);
            if (salary != null)
            {
                if (MessageBox.Show("Удалить выбранную запись?", "Подтвердите", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    App.Context.AVTO_Zarplata.Remove(salary);
                    App.Context.SaveChanges();
                    LoadData();
                    MessageBox.Show("Запись удалена.");
                }
            }
        }

        private void BtnAddManual_Click(object sender, RoutedEventArgs e)
        {
            new SalaryManualWindow { Owner = this }.ShowDialog();
            LoadData();
        }

        private void BtnCalculateSalary_Click(object sender, RoutedEventArgs e)
        {
            new SalaryCalcWindow { Owner = this }.ShowDialog();
            LoadData();
        }

        private class EmployeeView
        {
            public int ID_Sotrudnik { get; set; }
            public string Familiya { get; set; }
            public string Imya { get; set; }
            public string DoljnostName { get; set; }
            public string Kvalifikaciya { get; set; }
            public decimal? Stavka_v_chas { get; set; }
        }

        private class WorkHistoryView
        {
            public string Mechanic { get; set; }
            public string Usluga { get; set; }
            public DateTime? DataVremya { get; set; }
            public string Status { get; set; }
        }

        private class ScheduleView
        {
            public string Sotrudnik { get; set; }
            public DateTime? Data { get; set; }
            public int? Chasi_raboti { get; set; }
        }

        private class SalaryView
        {
            public int ID_zarplata { get; set; }
            public string Employee { get; set; }
            public decimal? Stavka_v_chas { get; set; }
            public decimal? Chasi_raboti { get; set; }
            public decimal? Premiya { get; set; }
            public string Period { get; set; }
            public decimal? Summa { get; set; }
        }
    }
}
