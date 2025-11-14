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
using System.Windows.Controls.Primitives;


namespace Avtoservis
{
    public partial class MechanicWindow : Window
    {
        private AVTO_Sotrudnik current;
        private DateTime currentMonth;
        private DateTime? selectedDay;
        private List<MechanicZapisView> _myRecords = new List<MechanicZapisView>();
        private List<MechanicSalaryView> _mySalary = new List<MechanicSalaryView>();

        public MechanicWindow(AVTO_Sotrudnik loggedUser)
        {
            InitializeComponent();
            current = loggedUser;
            txtHello.Text = $"Здравствуйте, {current.Familiya} {current.Imya}";
            LoadZapis();
            LoadSalary();

            currentMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            DrawCalendar();
        }

        private void LoadZapis()
        {
            _myRecords = App.Context.AVTO_Zapis
                .Where(z => z.ID_Sotrudnik == current.ID_Sotrudnik)
                .Select(z => new MechanicZapisView
                {
                    ClientName = z.AVTO_Klient.Familiya + " " + z.AVTO_Klient.Imya,
                    Usluga = z.AVTO_Usluga.Nazvanie,
                    Data_vremya = z.Data_vremya,
                    Avtomobil = z.Avtomobil
                })
                .OrderByDescending(z => z.Data_vremya)
                .ToList();

            ApplyMechanicZapisFilter();
        }

        private void LoadSalary()
        {
            decimal st = current.Stavka_v_chas ?? 0;
            _mySalary = App.Context.AVTO_Zarplata
                .Where(z => z.Sotrudnik == current.ID_Sotrudnik)
                .Select(z => new MechanicSalaryView
                {
                    Period = z.Period,
                    Chasi_raboti = z.Chasi_raboti,
                    Premiya = z.Premiya,
                    Stavka = st,
                    Summa = st * z.Chasi_raboti + (z.Premiya ?? 0)
                })
                .OrderByDescending(z => z.Period)
                .ToList();

            RefreshMechanicSalaryPeriods();
            ApplyMechanicSalaryFilter();
        }

        private void MechanicZapisSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyMechanicZapisFilter();

        private void MechanicZapisDate_Changed(object sender, SelectionChangedEventArgs e) => ApplyMechanicZapisFilter();

        private void MechanicSalarySearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyMechanicSalaryFilter();

        private void MechanicSalaryPeriod_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyMechanicSalaryFilter();

        private void BtnResetMechanicZapisFilter_Click(object sender, RoutedEventArgs e)
        {
            txtMechanicZapisSearch.Clear();
            if (dpMechanicZapisDate != null)
                dpMechanicZapisDate.SelectedDate = null;
        }

        private void BtnResetMechanicSalaryFilter_Click(object sender, RoutedEventArgs e)
        {
            txtMechanicSalarySearch.Clear();
            if (cmbMechanicSalaryPeriod != null && cmbMechanicSalaryPeriod.Items.Count > 0)
                cmbMechanicSalaryPeriod.SelectedIndex = 0;
        }

        private void RefreshMechanicSalaryPeriods()
        {
            if (cmbMechanicSalaryPeriod == null)
                return;

            var previous = GetComboText(cmbMechanicSalaryPeriod);
            var periods = new List<string> { "Все периоды" };
            periods.AddRange(_mySalary.Select(s => s.Period).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct().OrderByDescending(x => x));

            cmbMechanicSalaryPeriod.ItemsSource = periods;

            if (!string.IsNullOrEmpty(previous) && periods.Contains(previous))
                cmbMechanicSalaryPeriod.SelectedItem = previous;
            else
                cmbMechanicSalaryPeriod.SelectedIndex = 0;
        }

        private void ApplyMechanicZapisFilter()
        {
            if (dgZapis == null)
                return;

            IEnumerable<MechanicZapisView> query = _myRecords;

            var search = txtMechanicZapisSearch?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                search = search.ToLower();
                query = query.Where(r =>
                    (!string.IsNullOrEmpty(r.ClientName) && r.ClientName.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(r.Usluga) && r.Usluga.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(r.Avtomobil) && r.Avtomobil.ToLower().Contains(search)));
            }

            if (dpMechanicZapisDate?.SelectedDate != null)
            {
                var date = dpMechanicZapisDate.SelectedDate.Value.Date;
                query = query.Where(r => r.Data_vremya.HasValue && r.Data_vremya.Value.Date == date);
            }

            dgZapis.ItemsSource = query.ToList();
        }

        private void ApplyMechanicSalaryFilter()
        {
            if (dgSalary == null)
                return;

            IEnumerable<MechanicSalaryView> query = _mySalary;

            var search = txtMechanicSalarySearch?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                search = search.ToLower();
                query = query.Where(s =>
                    !string.IsNullOrEmpty(s.Period) && s.Period.ToLower().Contains(search));
            }

            var period = GetComboText(cmbMechanicSalaryPeriod);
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

        private void DrawCalendar()
        {
            daysGrid.Children.Clear();

            txtMonth.Text = $"{currentMonth:MMMM yyyy}";
            int daysInMonth = DateTime.DaysInMonth(currentMonth.Year, currentMonth.Month);
            DateTime startDate = new DateTime(currentMonth.Year, currentMonth.Month, 1);
            int offset = ((int)startDate.DayOfWeek + 6) % 7;

            var monthDays = App.Context.AVTO_Graphik_raboti
                .Where(g => g.Data.Month == currentMonth.Month && g.Data.Year == currentMonth.Year)
                .Select(g => new
                {
                    g.Data,
                    g.Chasi_raboti,
                    Mechanic = App.Context.AVTO_Sotrudnik.FirstOrDefault(s => s.ID_Sotrudnik == g.Sotrudnik)
                })
                .ToList();

            for (int i = 0; i < offset; i++)
                daysGrid.Children.Add(new Border { Background = Brushes.Transparent });

            for (int day = 1; day <= daysInMonth; day++)
            {
                DateTime date = new DateTime(currentMonth.Year, currentMonth.Month, day);
                var record = monthDays.FirstOrDefault(x => x.Data == date);

                var border = new Border
                {
                    BorderBrush = Brushes.Gray,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Margin = new Thickness(3),
                    Padding = new Thickness(5),
                    Background = Brushes.LightGreen
                };

                var stack = new StackPanel();

                stack.Children.Add(new TextBlock
                {
                    Text = day.ToString(),
                    FontSize = 22,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center
                });

                if (record != null)
                {
                    string mechName = $"{record.Mechanic.Familiya} {record.Mechanic.Imya}";
                    stack.Children.Add(new TextBlock
                    {
                        Text = $"Часы: {record.Chasi_raboti}",
                        HorizontalAlignment = HorizontalAlignment.Center,
                        FontSize = 14
                    });
                    stack.Children.Add(new TextBlock
                    {
                        Text = mechName,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        FontSize = 12,
                        Foreground = Brushes.DarkSlateGray
                    });

                    if (record.Mechanic.ID_Sotrudnik == current.ID_Sotrudnik)
                        border.Background = Brushes.LightCoral;
                    else
                        border.Background = Brushes.LightGray;
                }

                border.Child = stack;

                border.MouseDown += (s, e) =>
                {
                    selectedDay = date;
                    foreach (Border b in daysGrid.Children.OfType<Border>())
                        b.BorderBrush = Brushes.Gray;

                    border.BorderBrush = Brushes.DarkBlue;
                };

                daysGrid.Children.Add(border);
            }
        }

        private void BtnAddShift_Click(object sender, RoutedEventArgs e)
        {
            if (selectedDay == null)
            {
                MessageBox.Show("Выберите день (кликните на карточку).");
                return;
            }

            if (cmbHour.SelectedItem == null)
            {
                MessageBox.Show("Выберите количество часов!");
                return;
            }

            int hours = int.Parse(((ComboBoxItem)cmbHour.SelectedItem).Content.ToString());
            DateTime date = selectedDay.Value.Date;

            bool exists = App.Context.AVTO_Graphik_raboti.Any(g => g.Data == date);
            if (exists)
            {
                MessageBox.Show("На этот день уже есть смена!");
                return;
            }

            var rec = new AVTO_Graphik_raboti
            {
                Data = date,
                Chasi_raboti = hours,
                Sotrudnik = current.ID_Sotrudnik
            };

            App.Context.AVTO_Graphik_raboti.Add(rec);
            App.Context.SaveChanges();

            MessageBox.Show("Смена успешно добавлена!");
            DrawCalendar();
        }

        private void PrevMonth_Click(object sender, RoutedEventArgs e)
        {
            currentMonth = currentMonth.AddMonths(-1);
            DrawCalendar();
        }

        private void NextMonth_Click(object sender, RoutedEventArgs e)
        {
            currentMonth = currentMonth.AddMonths(1);
            DrawCalendar();
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            new MainWindow().Show();
            Close();
        }

        private class MechanicZapisView
        {
            public string ClientName { get; set; }
            public string Usluga { get; set; }
            public DateTime? Data_vremya { get; set; }
            public string Avtomobil { get; set; }
        }

        private class MechanicSalaryView
        {
            public string Period { get; set; }
            public decimal? Chasi_raboti { get; set; }
            public decimal? Premiya { get; set; }
            public decimal Stavka { get; set; }
            public decimal? Summa { get; set; }
        }
    }
}
