using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Threading;

namespace jakiś_kalendarz
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer _dispatcherTimer = new();
        private readonly HttpClient _httpClient = new();

        private const string PoznanUrl = "https://api.open-meteo.com/v1/forecast?latitude=52.4069&longitude=16.9299&current=temperature_2m,wind_speed_10m,weather_code";
        private const string WarsawUrl = "https://api.open-meteo.com/v1/forecast?latitude=52.2297&longitude=21.0122&current=temperature_2m,wind_speed_10m,weather_code";

        public MainWindow()
        {
            InitializeComponent();
            UpdateClock();

            _dispatcherTimer.Interval = TimeSpan.FromSeconds(1);
            _dispatcherTimer.Tick += Timer_Tick;
            _dispatcherTimer.Start();
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            UpdateClock();
        }

        private void UpdateClock()
        {
            DateTime now = DateTime.Now;
            TimeText.Text = now.ToString("HH:mm:ss");
            DateText.Text = now.ToString("dd.MM.yyyy");
        }

        private async Task LoadWeatherAsync(string requestUrl, string cityName)
        {
            WarsawButton.IsEnabled = false;
            PoznanButton.IsEnabled = false;
            StatusText.Text = $"Pobieram pogodę dla miasta: {cityName}...";
            DownloadedText.Text = string.Empty;
            WeatherResultPanel.Visibility = Visibility.Collapsed;
            ErrorText.Visibility = Visibility.Collapsed;

            try
            {
                string json = await _httpClient.GetStringAsync(requestUrl);
                using JsonDocument document = JsonDocument.Parse(json);
                JsonElement current = document.RootElement.GetProperty("current");

                double temperature = current.GetProperty("temperature_2m").GetDouble();
                double windSpeed = current.GetProperty("wind_speed_10m").GetDouble();
                int weatherCode = current.GetProperty("weather_code").GetInt32();
                CultureInfo polish = CultureInfo.GetCultureInfo("pl-PL");

                TemperatureText.Text = $"Temperatura: {temperature.ToString("0.0", polish)} °C";
                WindSpeedText.Text = $"Prędkość wiatru: {windSpeed.ToString("0.0", polish)} km/h";
                WeatherDescriptionText.Text = $"Pogoda: {DescribeWeatherCode(weatherCode)}";
                WeatherResultPanel.Visibility = Visibility.Visible;
                DownloadedText.Text = $"Pobrano o {DateTime.Now:HH:mm:ss}";
                StatusText.Text = $"Pogoda dla miasta: {cityName}";
            }
            catch (Exception exception) when (
                exception is HttpRequestException or TaskCanceledException or JsonException or
                KeyNotFoundException or InvalidOperationException or FormatException)
            {
                ErrorText.Text = "Nie udało się pobrać pogody.";
                ErrorText.Visibility = Visibility.Visible;
                StatusText.Text = "Wystąpił problem podczas pobierania danych.";
            }
            finally
            {
                WarsawButton.IsEnabled = true;
                PoznanButton.IsEnabled = true;
            }
        }

        private static string DescribeWeatherCode(int weatherCode)
        {
            return weatherCode switch
            {
                0 => "bezchmurnie",
                1 or 2 or 3 => "zachmurzenie",
                45 or 48 => "mgła",
                61 or 63 or 65 => "deszcz",
                71 or 73 or 75 => "śnieg",
                95 => "burza",
                _ => "nieznana pogoda"
            };
        }

        private async void PoznanButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadWeatherAsync(PoznanUrl, "Poznań");
        }

        private async void WarsawButton_Click(object sender, RoutedEventArgs e)
        {
            await LoadWeatherAsync(WarsawUrl, "Warszawa");
        }
    }
}