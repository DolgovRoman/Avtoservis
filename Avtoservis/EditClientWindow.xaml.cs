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
    public partial class EditClientWindow : Window
    {
        private AVTO_Klient current;

        public EditClientWindow(AVTO_Klient client)
        {
            InitializeComponent();

            cmbSkidka.ItemsSource = App.Context.AVTO_Skidka
                .OrderBy(s => s.Kol_vo_v_procentah)
                .ToList();

            current = client ?? new AVTO_Klient();

            if (client != null)
                FillFields();
        }

        private void FillFields()
        {
            tbFamiliya.Text = current.Familiya;
            tbImya.Text = current.Imya;
            tbOtchestvo.Text = current.Otchestvo;
            tbAdres.Text = current.Adres;
            tbPasport.Text = current.Pasport;
            tbTelefon.Text = current.Telefon;
            cmbSkidka.SelectedValue = current.Skidka;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                current.Familiya = tbFamiliya.Text.Trim();
                current.Imya = tbImya.Text.Trim();
                current.Otchestvo = tbOtchestvo.Text.Trim();
                current.Adres = tbAdres.Text.Trim();
                current.Pasport = tbPasport.Text.Trim();
                current.Telefon = tbTelefon.Text.Trim();
                current.Skidka = (int?)cmbSkidka.SelectedValue;

                if (current.ID_Klient == 0)
                    App.Context.AVTO_Klient.Add(current);

                App.Context.SaveChanges();
                MessageBox.Show("Клиент сохранён");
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