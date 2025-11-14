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
    public partial class EditWorkerWindow : Window
    {
        private AVTO_Sotrudnik current;

        public EditWorkerWindow(AVTO_Sotrudnik worker)
        {
            InitializeComponent();

            cmbDolzhnost.ItemsSource = App.Context.AVTO_Dolznost
                .OrderBy(d => d.Naimenovanie)
                .ToList();

            current = worker ?? new AVTO_Sotrudnik();

            if (worker != null)
                FillFields();
        }

        private void FillFields()
        {
            tbFamiliya.Text = current.Familiya;
            tbImya.Text = current.Imya;
            tbOtchestvo.Text = current.Otchestvo;
            tbKvalifikaciya.Text = current.Kvalifikaciya;
            tbStavka.Text = current.Stavka_v_chas?.ToString();
            tbNapravlenie.Text = current.Napravlenie_raboti;
            tbLogin.Text = current.Login;
            tbParol.Password = current.Parol;
            cmbDolzhnost.SelectedValue = current.Dolzhnost;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                current.Familiya = tbFamiliya.Text;
                current.Imya = tbImya.Text;
                current.Otchestvo = tbOtchestvo.Text;
                current.Kvalifikaciya = tbKvalifikaciya.Text;

                decimal stavka;
                current.Stavka_v_chas = decimal.TryParse(tbStavka.Text, out stavka) ? stavka : 0;

                current.Napravlenie_raboti = tbNapravlenie.Text;
                current.Login = tbLogin.Text;
                current.Parol = tbParol.Password;
                current.Dolzhnost = (int?)cmbDolzhnost.SelectedValue;

                if (current.ID_Sotrudnik == 0)
                    App.Context.AVTO_Sotrudnik.Add(current);

                App.Context.SaveChanges();
                MessageBox.Show("Сотрудник сохранён");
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