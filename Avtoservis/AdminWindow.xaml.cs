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
    public partial class AdminWindow : Window
    {
        private List<ClientView> _clients = new List<ClientView>();
        private List<WorkerView> _workers = new List<WorkerView>();
        private List<ServiceView> _services = new List<ServiceView>();
        private List<ZapisView> _records = new List<ZapisView>();
        private List<WorkView> _works = new List<WorkView>();

        public AdminWindow()
        {
            InitializeComponent();
            LoadAll();
        }

        private void LoadAll()
        {
            LoadClients();
            LoadWorkers();
            LoadServices();
            LoadZapis();
            LoadWorks();
        }

        private void LoadClients()
        {
            var clients = App.Context.AVTO_Klient.ToList();
            var discounts = App.Context.AVTO_Skidka.ToList();

            _clients = clients.Select(k =>
            {
                var s = discounts.FirstOrDefault(d => d.ID_Skidka == k.Skidka);
                return new ClientView
                {
                    ID_Klient = k.ID_Klient,
                    Familiya = k.Familiya,
                    Imya = k.Imya,
                    Telefon = k.Telefon,
                    Adres = k.Adres,
                    Skidka = s != null ? $"{s.Kol_vo_v_procentah:0.##} %" : "—",
                };
            })
            .OrderBy(x => x.Familiya)
            .ToList();

            ApplyClientFilter();
        }

        private void LoadWorkers()
        {
            _workers = App.Context.AVTO_Sotrudnik
                .Select(s => new WorkerView
                {
                    ID_Sotrudnik = s.ID_Sotrudnik,
                    Familiya = s.Familiya,
                    Imya = s.Imya,
                    DolzhnostName = s.AVTO_Dolznost.Naimenovanie,
                    Kvalifikaciya = s.Kvalifikaciya,
                    Stavka_v_chas = s.Stavka_v_chas,
                    Login = s.Login
                })
                .ToList();

            RefreshWorkerPositions();
            ApplyWorkerFilter();
        }

        private void LoadServices()
        {
            _services = App.Context.AVTO_Usluga
                .Select(u => new ServiceView
                {
                    ID_Usluga = u.ID_Usluga,
                    Nazvanie = u.Nazvanie,
                    Cena = u.Cena,
                    Srok_vipolneniya = u.Srok_vipolneniya
                })
                .OrderBy(u => u.Nazvanie)
                .ToList();

            ApplyServiceFilter();
        }

        private void LoadZapis()
        {
            _records = App.Context.AVTO_Zapis
                .Include(z => z.AVTO_Klient)
                .Include(z => z.AVTO_Sotrudnik)
                .Include(z => z.AVTO_Usluga)
                .Select(z => new ZapisView
                {
                    ID_Zapis = z.ID_Zapis,
                    KlientName = z.AVTO_Klient.Familiya + " " + z.AVTO_Klient.Imya,
                    SotrudnikName = z.AVTO_Sotrudnik.Familiya + " " + z.AVTO_Sotrudnik.Imya,
                    UslugaName = z.AVTO_Usluga.Nazvanie,
                    Data_vremya = z.Data_vremya,
                    Avtomobil = z.Avtomobil
                })
                .OrderByDescending(z => z.Data_vremya)
                .ToList();

            ApplyZapisFilter();
        }

        private void LoadWorks()
        {
            _works = App.Context.AVTO_Vipolnyaemaya_rabota
                .Include(w => w.AVTO_Zapis)
                .Include(w => w.AVTO_Zapis.AVTO_Klient)
                .Include(w => w.AVTO_Zapis.AVTO_Sotrudnik)
                .Include(w => w.AVTO_Zapis.AVTO_Usluga)
                .Select(w => new WorkView
                {
                    ID_Vipolnyaemaya_rabota = w.ID_Vipolnyaemaya_rabota,
                    Client = w.AVTO_Zapis.AVTO_Klient.Familiya + " " + w.AVTO_Zapis.AVTO_Klient.Imya,
                    Employee = w.AVTO_Zapis.AVTO_Sotrudnik.Familiya + " " + w.AVTO_Zapis.AVTO_Sotrudnik.Imya,
                    Car = w.AVTO_Zapis.Avtomobil,
                    Service = w.AVTO_Zapis.AVTO_Usluga.Nazvanie,
                    Status = w.Status
                })
                .OrderBy(w => w.Client)
                .ToList();

            ApplyWorksFilter();
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e) => LoadAll();

        private void BtnAddClient_Click(object sender, RoutedEventArgs e)
        {
            var wnd = new EditClientWindow(null);
            wnd.ShowDialog();
            LoadClients();
        }

        private void BtnEditClient_Click(object sender, RoutedEventArgs e)
        {
            if (dgClients.SelectedItem == null)
            {
                MessageBox.Show("Выберите клиента!");
                return;
            }

            var item = dgClients.SelectedItem;
            int id = (int)item.GetType().GetProperty("ID_Klient").GetValue(item);

            var client = App.Context.AVTO_Klient.FirstOrDefault(k => k.ID_Klient == id);
            if (client == null)
            {
                MessageBox.Show("Клиент не найден!");
                return;
            }

            var wnd = new EditClientWindow(client);
            wnd.ShowDialog();
            LoadClients();
        }

        private void BtnDeleteClient_Click(object sender, RoutedEventArgs e)
        {
            if (dgClients.SelectedItem == null)
            {
                MessageBox.Show("Выберите клиента!");
                return;
            }

            var item = dgClients.SelectedItem;
            int id = (int)item.GetType().GetProperty("ID_Klient").GetValue(item);
            var client = App.Context.AVTO_Klient.FirstOrDefault(k => k.ID_Klient == id);

            if (MessageBox.Show("Удалить клиента?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                App.Context.AVTO_Klient.Remove(client);
                App.Context.SaveChanges();
                LoadClients();
            }
        }

        private void BtnAddWorker_Click(object sender, RoutedEventArgs e)
        {
            var wnd = new EditWorkerWindow(null);
            wnd.ShowDialog();
            LoadWorkers();
        }

        private void BtnEditWorker_Click(object sender, RoutedEventArgs e)
        {
            if (dgWorkers.SelectedItem == null)
            {
                MessageBox.Show("Выберите сотрудника!");
                return;
            }

            var item = dgWorkers.SelectedItem;
            int id = (int)item.GetType().GetProperty("ID_Sotrudnik").GetValue(item);

            var worker = App.Context.AVTO_Sotrudnik.FirstOrDefault(s => s.ID_Sotrudnik == id);
            var wnd = new EditWorkerWindow(worker);
            wnd.ShowDialog();
            LoadWorkers();
        }

        private void BtnDeleteWorker_Click(object sender, RoutedEventArgs e)
        {
            if (dgWorkers.SelectedItem == null)
            {
                MessageBox.Show("Выберите сотрудника!");
                return;
            }

            var item = dgWorkers.SelectedItem;
            int id = (int)item.GetType().GetProperty("ID_Sotrudnik").GetValue(item);
            var worker = App.Context.AVTO_Sotrudnik.FirstOrDefault(s => s.ID_Sotrudnik == id);

            if (MessageBox.Show("Удалить сотрудника?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                App.Context.AVTO_Sotrudnik.Remove(worker);
                App.Context.SaveChanges();
                LoadWorkers();
            }
        }

        private void BtnAddService_Click(object sender, RoutedEventArgs e)
        {
            var wnd = new EditServiceWindow(null);
            wnd.ShowDialog();
            LoadServices();
        }

        private void BtnEditService_Click(object sender, RoutedEventArgs e)
        {
            if (dgServices.SelectedItem == null)
            {
                MessageBox.Show("Выберите услугу!");
                return;
            }

            var selected = dgServices.SelectedItem as ServiceView;
            if (selected == null)
            {
                MessageBox.Show("Не удалось определить услугу.");
                return;
            }

            var usluga = App.Context.AVTO_Usluga.FirstOrDefault(u => u.ID_Usluga == selected.ID_Usluga);
            if (usluga == null)
            {
                MessageBox.Show("Услуга не найдена.");
                return;
            }

            var wnd = new EditServiceWindow(usluga);
            wnd.ShowDialog();
            LoadServices();
        }

        private void BtnDeleteService_Click(object sender, RoutedEventArgs e)
        {
            if (dgServices.SelectedItem == null)
            {
                MessageBox.Show("Выберите услугу!");
                return;
            }

            var selected = dgServices.SelectedItem as ServiceView;
            if (selected == null)
            {
                MessageBox.Show("Не удалось определить услугу.");
                return;
            }

            var usluga = App.Context.AVTO_Usluga.FirstOrDefault(u => u.ID_Usluga == selected.ID_Usluga);
            if (usluga == null)
            {
                MessageBox.Show("Услуга не найдена.");
                return;
            }

            if (MessageBox.Show("Удалить услугу?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                App.Context.AVTO_Usluga.Remove(usluga);
                App.Context.SaveChanges();
                LoadServices();
            }
        }

        private void BtnAddZapis_Click(object sender, RoutedEventArgs e)
        {
            var wnd = new EditZapisWindow();
            wnd.ShowDialog();
            LoadZapis();
        }

        private void BtnEditZapis_Click(object sender, RoutedEventArgs e)
        {
            if (dgZapis.SelectedItem == null)
            {
                MessageBox.Show("Выберите запись!");
                return;
            }

            var item = dgZapis.SelectedItem;
            int id = (int)item.GetType().GetProperty("ID_Zapis").GetValue(item);
            var zapis = App.Context.AVTO_Zapis
                .Include(z => z.AVTO_Klient)
                .Include(z => z.AVTO_Sotrudnik)
                .Include(z => z.AVTO_Usluga)
                .FirstOrDefault(z => z.ID_Zapis == id);

            if (zapis == null)
            {
                MessageBox.Show("Запись не найдена!");
                return;
            }

            var wnd = new EditZapisWindow(zapis);
            wnd.ShowDialog();
            LoadZapis();
        }

        private void BtnDeleteZapis_Click(object sender, RoutedEventArgs e)
        {
            if (dgZapis.SelectedItem == null)
            {
                MessageBox.Show("Выберите запись!");
                return;
            }

            var item = dgZapis.SelectedItem;
            int id = (int)item.GetType().GetProperty("ID_Zapis").GetValue(item);
            var zapis = App.Context.AVTO_Zapis.FirstOrDefault(z => z.ID_Zapis == id);
            if (zapis == null)
            {
                MessageBox.Show("Запись не найдена!");
                return;
            }

            var relatedWork = App.Context.AVTO_Vipolnyaemaya_rabota.FirstOrDefault(w => w.Zapis == id);

            if (MessageBox.Show("Удалить запись вместе с данными о работе?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                if (relatedWork != null)
                    App.Context.AVTO_Vipolnyaemaya_rabota.Remove(relatedWork);

                App.Context.AVTO_Zapis.Remove(zapis);
                App.Context.SaveChanges();

                LoadZapis();
                LoadWorks();
            }
        }

        private void BtnChangeStatus_Click(object sender, RoutedEventArgs e)
        {
            if (dgWorks.SelectedItem == null)
            {
                MessageBox.Show("Выберите работу!");
                return;
            }
            if (cmbStatus.SelectedItem == null)
            {
                MessageBox.Show("Выберите статус!");
                return;
            }

            var item = dgWorks.SelectedItem;
            int id = (int)item.GetType().GetProperty("ID_Vipolnyaemaya_rabota").GetValue(item);

            var work = App.Context.AVTO_Vipolnyaemaya_rabota.First(w => w.ID_Vipolnyaemaya_rabota == id);
            work.Status = ((ComboBoxItem)cmbStatus.SelectedItem).Content.ToString();

            App.Context.SaveChanges();
            MessageBox.Show("Статус успешно изменён!");
            LoadWorks();
        }

        private void ClientSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyClientFilter();

        private void WorkerSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyWorkerFilter();

        private void WorkerFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyWorkerFilter();

        private void ServiceSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyServiceFilter();

        private void ServiceFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyServiceFilter();

        private void ZapisSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyZapisFilter();

        private void ZapisDateFilter_Changed(object sender, SelectionChangedEventArgs e) => ApplyZapisFilter();

        private void WorksSearch_TextChanged(object sender, TextChangedEventArgs e) => ApplyWorksFilter();

        private void WorksFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyWorksFilter();

        private void BtnResetClientFilter_Click(object sender, RoutedEventArgs e)
        {
            txtClientSearch.Clear();
        }

        private void BtnResetWorkerFilter_Click(object sender, RoutedEventArgs e)
        {
            txtWorkerSearch.Clear();
            if (cmbWorkerPositionFilter != null && cmbWorkerPositionFilter.Items.Count > 0)
                cmbWorkerPositionFilter.SelectedIndex = 0;
        }

        private void BtnResetServiceFilter_Click(object sender, RoutedEventArgs e)
        {
            txtServiceSearch.Clear();
            if (cmbServicePriceFilter != null)
                cmbServicePriceFilter.SelectedIndex = 0;
        }

        private void BtnResetZapisFilter_Click(object sender, RoutedEventArgs e)
        {
            txtZapisSearch.Clear();
            if (dpZapisDateFilter != null)
                dpZapisDateFilter.SelectedDate = null;
        }

        private void BtnResetWorksFilter_Click(object sender, RoutedEventArgs e)
        {
            txtWorksSearch.Clear();
            if (cmbWorkStatusFilter != null)
                cmbWorkStatusFilter.SelectedIndex = 0;
        }

        private void ApplyClientFilter()
        {
            if (dgClients == null)
                return;

            IEnumerable<ClientView> query = _clients;

            var search = txtClientSearch?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                search = search.ToLower();
                query = query.Where(c =>
                    (!string.IsNullOrEmpty(c.Familiya) && c.Familiya.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(c.Imya) && c.Imya.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(c.Telefon) && c.Telefon.ToLower().Contains(search)));
            }

            dgClients.ItemsSource = query.ToList();
        }

        private void RefreshWorkerPositions()
        {
            if (cmbWorkerPositionFilter == null)
                return;

            var previous = cmbWorkerPositionFilter.SelectedItem as string;
            var items = new List<string> { "Все должности" };
            items.AddRange(_workers.Select(w => w.DolzhnostName).Distinct().OrderBy(x => x));

            cmbWorkerPositionFilter.ItemsSource = items;

            if (!string.IsNullOrEmpty(previous) && items.Contains(previous))
                cmbWorkerPositionFilter.SelectedItem = previous;
            else
                cmbWorkerPositionFilter.SelectedIndex = 0;
        }

        private void ApplyWorkerFilter()
        {
            if (dgWorkers == null)
                return;

            IEnumerable<WorkerView> query = _workers;

            var search = txtWorkerSearch?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                search = search.ToLower();
                query = query.Where(w =>
                    (!string.IsNullOrEmpty(w.Familiya) && w.Familiya.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(w.Imya) && w.Imya.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(w.Login) && w.Login.ToLower().Contains(search)));
            }

            if (cmbWorkerPositionFilter?.SelectedItem is string selected && selected != "Все должности")
                query = query.Where(w => w.DolzhnostName == selected);

            dgWorkers.ItemsSource = query.ToList();
        }

        private void ApplyServiceFilter()
        {
            if (dgServices == null)
                return;

            IEnumerable<ServiceView> query = _services;

            var search = txtServiceSearch?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                search = search.ToLower();
                query = query.Where(s =>
                    !string.IsNullOrEmpty(s.Nazvanie) && s.Nazvanie.ToLower().Contains(search));
            }

            var priceRange = (cmbServicePriceFilter?.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (priceRange == "До 1000 ₽")
                query = query.Where(s => (s.Cena ?? 0) <= 1000);
            else if (priceRange == "1000 - 3000 ₽")
                query = query.Where(s => (s.Cena ?? 0) > 1000 && (s.Cena ?? 0) <= 3000);
            else if (priceRange == "Более 3000 ₽")
                query = query.Where(s => (s.Cena ?? 0) > 3000);

            dgServices.ItemsSource = query.ToList();
        }

        private void ApplyZapisFilter()
        {
            if (dgZapis == null)
                return;

            IEnumerable<ZapisView> query = _records;

            var search = txtZapisSearch?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                search = search.ToLower();
                query = query.Where(r =>
                    (!string.IsNullOrEmpty(r.KlientName) && r.KlientName.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(r.SotrudnikName) && r.SotrudnikName.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(r.UslugaName) && r.UslugaName.ToLower().Contains(search)));
            }

            if (dpZapisDateFilter?.SelectedDate != null)
            {
                var date = dpZapisDateFilter.SelectedDate.Value.Date;
                query = query.Where(r => r.Data_vremya.HasValue && r.Data_vremya.Value.Date == date);
            }

            dgZapis.ItemsSource = query.ToList();
        }

        private void ApplyWorksFilter()
        {
            if (dgWorks == null)
                return;

            IEnumerable<WorkView> query = _works;

            var search = txtWorksSearch?.Text?.Trim();
            if (!string.IsNullOrEmpty(search))
            {
                search = search.ToLower();
                query = query.Where(w =>
                    (!string.IsNullOrEmpty(w.Client) && w.Client.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(w.Employee) && w.Employee.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(w.Service) && w.Service.ToLower().Contains(search)) ||
                    (!string.IsNullOrEmpty(w.Car) && w.Car.ToLower().Contains(search)));
            }

            var status = (cmbWorkStatusFilter?.SelectedItem as ComboBoxItem)?.Content?.ToString();
            if (!string.IsNullOrEmpty(status) && status != "Все статусы")
                query = query.Where(w => string.Equals(w.Status, status, StringComparison.OrdinalIgnoreCase));

            dgWorks.ItemsSource = query.ToList();
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            new MainWindow().Show();
            Close();
        }

        private class ClientView
        {
            public int ID_Klient { get; set; }
            public string Familiya { get; set; }
            public string Imya { get; set; }
            public string Telefon { get; set; }
            public string Adres { get; set; }
            public string Skidka { get; set; }
        }

        private class WorkerView
        {
            public int ID_Sotrudnik { get; set; }
            public string Familiya { get; set; }
            public string Imya { get; set; }
            public string DolzhnostName { get; set; }
            public string Kvalifikaciya { get; set; }
            public decimal? Stavka_v_chas { get; set; }
            public string Login { get; set; }
        }

        private class ServiceView
        {
            public int ID_Usluga { get; set; }
            public string Nazvanie { get; set; }
            public decimal? Cena { get; set; }
            public string Srok_vipolneniya { get; set; }
        }

        private class ZapisView
        {
            public int ID_Zapis { get; set; }
            public string KlientName { get; set; }
            public string SotrudnikName { get; set; }
            public string UslugaName { get; set; }
            public DateTime? Data_vremya { get; set; }
            public string Avtomobil { get; set; }
        }

        private class WorkView
        {
            public int ID_Vipolnyaemaya_rabota { get; set; }
            public string Client { get; set; }
            public string Employee { get; set; }
            public string Car { get; set; }
            public string Service { get; set; }
            public string Status { get; set; }
        }
    }
}