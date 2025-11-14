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
using System.Data.Entity;

namespace Avtoservis
{
    public partial class EditZapisWindow : Window
    {
        private AVTO_Zapis current;

        public EditZapisWindow()
        {
            InitializeComponent();
            current = new AVTO_Zapis();

            LoadClients();
            LoadWorkersOnlyMechanics();
            LoadServices();

            dpDate.SelectedDate = DateTime.Today;
            LoadFullScheduleForMechanics();
        }

        public EditZapisWindow(AVTO_Zapis existing) : this()
        {
            if (existing == null) return;

            current = existing;
            Title = "Редактирование записи";

            cmbClient.SelectedValue = existing.ID_Klient;
            cmbWorker.SelectedValue = existing.ID_Sotrudnik;
            cmbUsluga.SelectedValue = existing.ID_usluga;
            dpDate.SelectedDate = existing.Data_vremya.Date;
            tbTime.Text = existing.Data_vremya.ToString("HH:mm");
            tbCar.Text = existing.Avtomobil;
        }

        private void LoadClients()
        {
            cmbClient.ItemsSource = App.Context.AVTO_Klient
                .Select(k => new
                {
                    k.ID_Klient,
                    FullName = (k.Familiya + " " + k.Imya + " " + (k.Otchestvo ?? "")).Trim()
                })
                .OrderBy(k => k.FullName)
                .ToList();
        }

        private void LoadWorkersOnlyMechanics()
        {
            cmbWorker.ItemsSource = App.Context.AVTO_Sotrudnik
                .Where(s => s.Dolzhnost == 3)
                .Select(s => new
                {
                    s.ID_Sotrudnik,
                    FullName = (s.Familiya + " " + s.Imya + " " + (s.Otchestvo ?? "")).Trim()
                })
                .OrderBy(s => s.FullName)
                .ToList();
        }

        private void LoadServices()
        {
            cmbUsluga.ItemsSource = App.Context.AVTO_Usluga
                .OrderBy(u => u.Nazvanie)
                .ToList();
        }

        private void LoadFullScheduleForMechanics()
        {
            var schedules = App.Context.AVTO_Graphik_raboti
                .Include(g => g.AVTO_Sotrudnik)
                .Where(g => g.AVTO_Sotrudnik.Dolzhnost == 3)
                .OrderBy(g => g.Data)
                .ToList();

            var allZapis = App.Context.AVTO_Zapis
                .Include(z => z.AVTO_Sotrudnik)
                .Include(z => z.AVTO_Usluga)
                .ToList();

            dgSchedule.ItemsSource = BuildScheduleRows(schedules, allZapis);
        }

        private void cmbWorker_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbWorker.SelectedValue == null)
            {
                LoadFullScheduleForMechanics();
                return;
            }

            int id = (int)cmbWorker.SelectedValue;

            var schedules = App.Context.AVTO_Graphik_raboti
                .Include(g => g.AVTO_Sotrudnik)
                .Where(g => g.Sotrudnik == id)
                .OrderBy(g => g.Data)
                .ToList();

            var zapis = App.Context.AVTO_Zapis
                .Include(z => z.AVTO_Sotrudnik)
                .Include(z => z.AVTO_Usluga)
                .Where(z => z.ID_Sotrudnik == id)
                .ToList();

            dgSchedule.ItemsSource = BuildScheduleRows(schedules, zapis);
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (cmbClient.SelectedValue == null || cmbWorker.SelectedValue == null ||
                    cmbUsluga.SelectedValue == null || dpDate.SelectedDate == null ||
                    string.IsNullOrWhiteSpace(tbTime.Text))
                {
                    MessageBox.Show("Заполните все поля!");
                    return;
                }

                var carText = tbCar.Text?.Trim();
                if (string.IsNullOrEmpty(carText))
                {
                    MessageBox.Show("Укажите автомобиль клиента.");
                    return;
                }

                int workerId = (int)cmbWorker.SelectedValue;
                int clientId = (int)cmbClient.SelectedValue;
                int uslugaId = (int)cmbUsluga.SelectedValue;
                DateTime selectedDate = dpDate.SelectedDate.Value.Date;

                if (!TimeSpan.TryParse(tbTime.Text, out TimeSpan startTime))
                {
                    MessageBox.Show("Введите корректное время (ЧЧ:ММ)");
                    return;
                }

                DateTime startDateTime = selectedDate.Add(startTime);
                var usluga = App.Context.AVTO_Usluga.First(u => u.ID_Usluga == uslugaId);
                TimeSpan duration = ParseDuration(usluga.Srok_vipolneniya);
                DateTime endDateTime = startDateTime.Add(duration);

                var shift = GetShiftRecord(workerId, selectedDate);
                if (shift == null)
                {
                    MessageBox.Show("Выбранный механик не работает в указанную дату.");
                    return;
                }

                int shiftHours = shift.Chasi_raboti ?? 0;
                if (shiftHours <= 0)
                {
                    MessageBox.Show("Для выбранной смены не указаны часы работы.");
                    return;
                }

                DateTime shiftStart = selectedDate.AddHours(10);
                DateTime shiftEnd = shiftStart.AddHours(shiftHours);

                if (startDateTime < shiftStart || endDateTime > shiftEnd)
                {
                    MessageBox.Show($"Запись возможна только в пределах смены: {shiftStart:HH:mm} - {shiftEnd:HH:mm}.");
                    return;
                }

                if (HasOverlappingRecord(workerId, startDateTime, endDateTime))
                {
                    MessageBox.Show("На это время уже есть запись для выбранного механика.");
                    return;
                }

                bool isNewRecord = current.ID_Zapis == 0;

                if (current.ID_Zapis == 0)
                {
                    current = new AVTO_Zapis
                    {
                        ID_Klient = clientId,
                        ID_Sotrudnik = workerId,
                        ID_usluga = uslugaId,
                        Data_vremya = startDateTime,
                        Avtomobil = carText
                    };

                    App.Context.AVTO_Zapis.Add(current);
                    App.Context.SaveChanges();

                    var work = new AVTO_Vipolnyaemaya_rabota
                    {
                        Zapis = current.ID_Zapis,
                        Status = "Не выполнено"
                    };
                    App.Context.AVTO_Vipolnyaemaya_rabota.Add(work);
                }
                else
                {
                    current.ID_Klient = clientId;
                    current.ID_Sotrudnik = workerId;
                    current.ID_usluga = uslugaId;
                    current.Data_vremya = startDateTime;
                    current.Avtomobil = carText;
                }

                App.Context.SaveChanges();
                MessageBox.Show(isNewRecord ? "Запись успешно добавлена!" : "Изменения успешно сохранены!");
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }

        private AVTO_Graphik_raboti GetShiftRecord(int workerId, DateTime date)
        {
            var day = date.Date;
            return App.Context.AVTO_Graphik_raboti
                .FirstOrDefault(g => g.Sotrudnik == workerId && DbFunctions.TruncateTime(g.Data) == day);
        }

        private bool HasOverlappingRecord(int workerId, DateTime startDateTime, DateTime endDateTime)
        {
            var records = App.Context.AVTO_Zapis
                .Include(z => z.AVTO_Usluga)
                .Where(z => z.ID_Sotrudnik == workerId && z.ID_Zapis != current.ID_Zapis)
                .ToList();

            foreach (var record in records)
            {
                var duration = ParseDuration(record.AVTO_Usluga?.Srok_vipolneniya);
                var existingStart = record.Data_vremya;
                var existingEnd = existingStart.Add(duration);

                if (startDateTime < existingEnd && endDateTime > existingStart)
                    return true;
            }

            return false;
        }

        private List<ScheduleRow> BuildScheduleRows(IEnumerable<AVTO_Graphik_raboti> schedules, IEnumerable<AVTO_Zapis> zapis)
        {
            var busyList = zapis?.ToList() ?? new List<AVTO_Zapis>();
            var rows = new List<ScheduleRow>();

            foreach (var graph in schedules)
            {
                var worker = graph.AVTO_Sotrudnik;
                if (worker == null)
                    continue;

                var busyForDay = busyList
                    .Where(z => z.ID_Sotrudnik == worker.ID_Sotrudnik && z.Data_vremya.Date == graph.Data.Date)
                    .ToList();

                rows.Add(new ScheduleRow
                {
                    Worker = $"{worker.Familiya} {worker.Imya}",
                    Date = graph.Data,
                    WorkingHours = graph.Chasi_raboti?.ToString() ?? "—",
                    Status = FormatBusyStatus(busyForDay)
                });
            }

            return rows
                .OrderBy(r => r.Date)
                .ToList();
        }

        private string FormatBusyStatus(IEnumerable<AVTO_Zapis> busyRecords)
        {
            var list = busyRecords?.ToList() ?? new List<AVTO_Zapis>();
            if (!list.Any())
                return "Свободно";

            var intervals = list.Select(z =>
            {
                var duration = ParseDuration(z.AVTO_Usluga?.Srok_vipolneniya);
                var start = z.Data_vremya;
                var end = start.Add(duration);
                return $"{start:HH:mm}-{end:HH:mm}";
            });

            return "Занято: " + string.Join(", ", intervals);
        }

        private TimeSpan ParseDuration(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return TimeSpan.FromHours(1);
            s = s.ToLower();

            int num = 0;
            foreach (var part in s.Split(' '))
                if (int.TryParse(part, out num))
                    break;

            if (s.Contains("час")) return TimeSpan.FromHours(num);
            if (s.Contains("мин")) return TimeSpan.FromMinutes(num);
            return TimeSpan.FromHours(1);
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e) => Close();

        private class ScheduleRow
        {
            public string Worker { get; set; }
            public DateTime Date { get; set; }
            public string WorkingHours { get; set; }
            public string Status { get; set; }
        }
    }
}