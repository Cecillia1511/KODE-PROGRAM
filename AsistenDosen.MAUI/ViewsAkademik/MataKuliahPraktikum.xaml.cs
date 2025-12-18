using Microsoft.Maui.Controls;
using Microsoft.Maui.Platform;
using System;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Net.Http.Json;

namespace AsistenDosen.MAUI.ViewsAkademik
{
    public partial class MataKuliahPraktikum : ContentPage
    {
        private readonly HttpClient _httpClient = new HttpClient();

        private const string BaseUrl = "https://localhost:44356/api/DataMaster/matakuliahpraktikum";

        public ObservableCollection<MataKuliahModel> MKData { get; set; } = new();
        private string selectedOldKode = null;

        private List<MataKuliahModel> _allMK = new();

        public MataKuliahPraktikum()
        {
            InitializeComponent();
            MKList.ItemsSource = MKData;
            LoadData();
        }

        // 🔹 Ambil data dari API
        private async void LoadData()
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<ApiResponse>(BaseUrl);
                MKData.Clear();
                _allMK.Clear();

                if (response?.Data != null)
                {
                    foreach (var item in response.Data)
                    {
                        MKData.Add(item);
                        _allMK.Add(item);
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal memuat data: {ex.Message}", "OK");
            }
        }

        // 🔹 Simpan / Update data
        private async void OnSimpanClicked(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(EntryKodeMK.Text) ||
                string.IsNullOrWhiteSpace(EntryNamaMK.Text) ||
                string.IsNullOrWhiteSpace(EntrySKS.Text) ||
                PickerKategori.SelectedItem == null)
            {
                await DisplayAlert("Peringatan", "Harap isi semua field.", "OK");
                return;
            }

            if (!int.TryParse(EntrySKS.Text, out int sks))
            {
                await DisplayAlert("Error", "Nilai SKS harus berupa angka.", "OK");
                return;
            }

            string kategoriValue = PickerKategori.SelectedItem.ToString() switch
            {
                "Praktikum" => "K1",
                "Asistensi" => "K2",
                _ => null
            };


            var mk = new MataKuliahModel
            {
                Kode_MK = EntryKodeMK.Text.Trim(),
                NamaMK = EntryNamaMK.Text.Trim(),
                SKS = EntrySKS.Text.Trim(),
                Kategori_ID = kategoriValue
            };

            try
            {
                HttpResponseMessage result;

                if (selectedOldKode == null)
                {
                    // Tambah data baru
                    result = await _httpClient.PostAsJsonAsync(BaseUrl, mk);
                }
                else
                {
                    // Update data
                    var url = $"{BaseUrl}/update/{selectedOldKode}";
                    result = await _httpClient.PutAsJsonAsync(url, mk);
                }

                if (result.IsSuccessStatusCode)
                {
                    await DisplayAlert("Sukses", "✅ Data mata kuliah berhasil disimpan.", "OK");
                    ClearForm();
                    LoadData();
                }
                else
                {
                    await DisplayAlert("Gagal", "❌ Terjadi kesalahan saat menyimpan data.", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Gagal menghubungi server: {ex.Message}", "OK");
            }
        }

        // 🔹 Edit data (isi form dengan data lama)
        private async void OnEditClicked(object sender, EventArgs e)
        {
            var button = sender as Button;
            var mk = button?.CommandParameter as MataKuliahModel;
            if (mk == null) return;

            selectedOldKode = mk.Kode_MK;
            EntryKodeMK.Text = mk.Kode_MK;
            EntryNamaMK.Text = mk.NamaMK;
            EntrySKS.Text = mk.SKS.ToString();

            // Pilih kategori di picker
            if (mk.Kategori_ID == "K1")
                PickerKategori.SelectedItem = "Praktikum";
            else if (mk.Kategori_ID == "K2")
                PickerKategori.SelectedItem = "Asistensi";

            await MainScrollView.ScrollToAsync(0, 0, true);
        }

        // 🔹 Hapus data mata kuliah
        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is MataKuliahModel mk)
            {
                bool confirm = await DisplayAlert("Konfirmasi",
                    $"Apakah Anda yakin ingin menghapus mata kuliah {mk.NamaMK} ({mk.Kode_MK})?",
                    "Ya", "Batal");

                if (!confirm)
                    return;

                try
                {
                    // 🔹 Buat URL lengkap dan tampilkan ke Output
                    var url = $"{BaseUrl}/{mk.Kode_MK}";
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] DELETE URL: {url}");

                    // 🔹 Eksekusi permintaan DELETE
                    var result = await _httpClient.DeleteAsync(url);

                    // 🔹 Tampilkan status respon ke Output
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] HTTP Status: {result.StatusCode}");
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] IsSuccessStatusCode: {result.IsSuccessStatusCode}");

                    var responseContent = await result.Content.ReadAsStringAsync();
                    System.Diagnostics.Debug.WriteLine($"[DEBUG] Response Content: {responseContent}");

                    if (result.IsSuccessStatusCode)
                    {
                        await DisplayAlert("Sukses", "✅ Mata kuliah berhasil dihapus.", "OK");
                        LoadData(); // refresh daftar
                    }
                    else
                    {
                        string userMessage;

                        if (responseContent.Contains("REFERENCE constraint", StringComparison.OrdinalIgnoreCase))
                        {
                            // kasus foreign key (data sedang dipakai)
                            userMessage = $"Mata kuliah \"{mk.NamaMK}\" tidak dapat dihapus karena sudah digunakan di jadwal atau periode lain.";
                        }
                        else
                        {
                            userMessage = "Terjadi kesalahan saat menghapus data. Silakan coba lagi nanti.";
                        }

                        await DisplayAlert("Tidak Dapat Dihapus ❌", userMessage, "OK");
                    }

                }
                catch (HttpRequestException httpEx)
                {
                    // 🔹 Error koneksi ke API
                    System.Diagnostics.Debug.WriteLine($"[HTTP ERROR] {httpEx}");
                    await DisplayAlert("Koneksi Error",
                        $"Tidak dapat menghubungi server.\n\nDetail: {httpEx.Message}",
                        "OK");
                }
                catch (Exception ex)
                {
                    // 🔹 Error umum lainnya
                    System.Diagnostics.Debug.WriteLine($"[EXCEPTION] {ex}");
                    await DisplayAlert("Error",
                        $"Terjadi kesalahan: {ex.Message}\n\nCek Output Window untuk detail lebih lanjut.",
                        "OK");
                }
            }
        }


        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            string keyword = e.NewTextValue?.ToLower() ?? "";

            // Jika kosong → kembalikan semua data
            if (string.IsNullOrWhiteSpace(keyword))
            {
                MKData.Clear();
                foreach (var item in _allMK)
                    MKData.Add(item);
                return;
            }

            // Filter Kode MK dan Nama MK
            var filtered = _allMK.Where(mk =>
                (mk.Kode_MK != null && mk.Kode_MK.ToLower().Contains(keyword)) ||
                (mk.NamaMK != null && mk.NamaMK.ToLower().Contains(keyword))
            );

            // Update list tampil
            MKData.Clear();
            foreach (var item in filtered)
                MKData.Add(item);
        }



        // 🔹 Bersihkan form input
        private void ClearForm()
        {
            selectedOldKode = null;
            EntryKodeMK.Text = string.Empty;
            EntryNamaMK.Text = string.Empty;
            EntrySKS.Text = string.Empty;
            PickerKategori.SelectedIndex = -1;
        }

        // 🔹 Model data
        public class MataKuliahModel
        {
            public string Kode_MK { get; set; }
            public string NamaMK { get; set; }
            public string SKS { get; set; }
            public string Kategori_ID { get; set; }
            public string NamaKategori { get; set; }
        }

        // 🔹 Respon API
        public class ApiResponse
        {
            public int StatusCode { get; set; }
            public string Message { get; set; }
            public MataKuliahModel[] Data { get; set; }
        }
    }
}
