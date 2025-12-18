using System;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Net.Http.Json;
using Microsoft.Maui.Controls;

namespace AsistenDosen.MAUI.ViewsAkademik
{
    public partial class Dosen : ContentPage
    {
        private readonly HttpClient _httpClient = new HttpClient();
        private const string BaseUrl = "https://localhost:44356/api/DataMaster/dosen";

        public ObservableCollection<DosenMaster> DosenData { get; set; } = new();
        private string selectedOldNIP = null; // buat nyimpen NIP lama waktu edit

        private List<DosenMaster> _allDosen = new();

        public Dosen()
        {
            InitializeComponent();
            DosenList.ItemsSource = DosenData;
            LoadData();
        }

        // ==============================
        // LOAD DATA
        // ==============================
        private async void LoadData()
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<ApiResponse>(BaseUrl);
                if (response?.Data == null)
                {
                    await DisplayAlert("Info", "Tidak ada data dosen ditemukan.", "OK");
                    return;
                }

                DosenData.Clear();
                _allDosen.Clear();

                foreach (var item in response.Data)
                {
                    DosenData.Add(item);
                    _allDosen.Add(item); // simpan untuk search
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal memuat data: {ex.Message}", "OK");
            }
        }


        // ==============================
        // SIMPAN DATA BARU
        // ==============================
        private async void OnSimpanClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EntryNIP.Text) || string.IsNullOrWhiteSpace(EntryNama.Text))
            {
                await DisplayAlert("Peringatan", "Harap isi semua field.", "OK");
                return;
            }

            var dataBaru = new DosenMaster
            {
                NIP = EntryNIP.Text.Trim(),
                NamaDosen = EntryNama.Text.Trim()
            };

            try
            {
                // kalau sedang edit (NIP lama terisi)
                if (!string.IsNullOrEmpty(selectedOldNIP))
                {
                    var url = $"{BaseUrl}/update/{selectedOldNIP}";
                    var result = await _httpClient.PutAsJsonAsync(url, dataBaru);

                    if (result.IsSuccessStatusCode)
                    {
                        await DisplayAlert("Sukses", "✅ Data dosen berhasil diperbarui.", "OK");
                        selectedOldNIP = null;
                        EntryNIP.Text = string.Empty;
                        EntryNama.Text = string.Empty;
                        LoadData();
                    }
                    else
                    {
                        await DisplayAlert("Gagal", "❌ Terjadi kesalahan saat memperbarui data.", "OK");
                    }
                }
                else // tambah baru
                {
                    var result = await _httpClient.PostAsJsonAsync(BaseUrl, dataBaru);
                    if (result.IsSuccessStatusCode)
                    {
                        await DisplayAlert("Sukses", "✅ Dosen baru berhasil ditambahkan.", "OK");
                        EntryNIP.Text = string.Empty;
                        EntryNama.Text = string.Empty;
                        LoadData();
                    }
                    else
                    {
                        await DisplayAlert("Gagal", "❌ Gagal menyimpan data.", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", ex.Message, "OK");
            }
        }

        // ==============================
        // PILIH DATA UNTUK EDIT
        // ==============================
        private async void OnEditClicked(object sender, EventArgs e)
        {
            var button = sender as Button;
            var selectedItem = button?.CommandParameter as DosenMaster;
            if (selectedItem == null)
            {
                await DisplayAlert("Peringatan", "Data dosen tidak ditemukan.", "OK");
                return;
            }

            // tampilkan ke form input
            selectedOldNIP = selectedItem.NIP;
            EntryNIP.Text = selectedItem.NIP;
            EntryNama.Text = selectedItem.NamaDosen;

            await MainScrollView.ScrollToAsync(0, 0, true);
        }


        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is DosenMaster data)
            {
                bool confirm = await DisplayAlert("Konfirmasi",
                    $"Apakah Anda yakin ingin menghapus dosen dengan NIP {data.NIP} - {data.NamaDosen} ?",
                    "Ya", "Batal");

                if (!confirm)
                    return;

                try
                {
                    var result = await _httpClient.DeleteAsync($"{BaseUrl}/{data.NIP}");

                    if (result.IsSuccessStatusCode)
                    {
                        await DisplayAlert("Sukses", "Data dosen berhasil dihapus.", "OK");
                        LoadData(); // refresh daftar
                    }
                    else
                    {
                        await DisplayAlert("Gagal", "Gagal menghapus data dosen.", "OK");
                    }
                }
                catch (Exception ex)
                {
                    await DisplayAlert("Error", $"Terjadi kesalahan: {ex.Message}", "OK");
                }
            }
        }


        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            string keyword = e.NewTextValue?.ToLower() ?? "";

            // Jika kosong → kembali semua data
            if (string.IsNullOrWhiteSpace(keyword))
            {
                DosenData.Clear();
                foreach (var item in _allDosen)
                    DosenData.Add(item);
                return;
            }

            // Filter berdasarkan NIP atau Nama Dosen
            var filtered = _allDosen.Where(d =>
                (!string.IsNullOrEmpty(d.NIP) && d.NIP.ToLower().Contains(keyword)) ||
                (!string.IsNullOrEmpty(d.NamaDosen) && d.NamaDosen.ToLower().Contains(keyword))
            );

            DosenData.Clear();
            foreach (var item in filtered)
                DosenData.Add(item);
        }


        // ==============================
        // MODEL KELAS
        // ==============================
        public class DosenMaster
        {
            public string NIP { get; set; }
            public string NamaDosen { get; set; }
        }

        public class ApiResponse
        {
            public int StatusCode { get; set; }
            public string Message { get; set; }
            public DosenMaster[] Data { get; set; }
        }
    }
}
