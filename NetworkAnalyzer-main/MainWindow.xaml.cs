using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace NetworkAnalyzer
{
    public partial class MainWindow : Window
    {
        private List<string> _urlHistory = new List<string>();

        public MainWindow()
        {
            InitializeComponent();
            LoadNetworkInterfaces();
        }

        private void LoadNetworkInterfaces()
        {
            try
            {
                NetworkInterface[] interfaces = NetworkInterface.GetAllNetworkInterfaces();
                InterfacesList.ItemsSource = interfaces;
                
                if (interfaces.Length > 0)
                {
                    InterfacesList.SelectedIndex = 0;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки интерфейсов: {ex.Message}");
            }
        }

        private void InterfacesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (InterfacesList.SelectedItem is NetworkInterface networkInterface)
            {
                DisplayInterfaceDetails(networkInterface);
            }
        }

        private void DisplayInterfaceDetails(NetworkInterface networkInterface)
        {
            try
            {
                TxtName.Text = $"📡 Имя: {networkInterface.Name}";
                
                IPInterfaceProperties ipProperties = networkInterface.GetIPProperties();
                
                var ipv4Address = ipProperties.UnicastAddresses
                    .FirstOrDefault(ip => ip.Address.AddressFamily == AddressFamily.InterNetwork);
                
                if (ipv4Address != null)
                {
                    TxtIP.Text = $"🌐 IP-адрес: {ipv4Address.Address}";
                    
                    if (ipv4Address.IPv4Mask != null)
                    {
                        TxtSubnet.Text = $"📋 Маска подсети: {ipv4Address.IPv4Mask}";
                    }
                    else
                    {
                        TxtSubnet.Text = "📋 Маска подсети: не определена";
                    }
                }
                else
                {
                    TxtIP.Text = "🌐 IP-адрес: не назначен";
                    TxtSubnet.Text = "📋 Маска подсети: —";
                }

                PhysicalAddress physicalAddress = networkInterface.GetPhysicalAddress();
                byte[] macBytes = physicalAddress.GetAddressBytes();
                
                if (macBytes.Length > 0)
                {
                    string macAddress = string.Join("-", macBytes.Select(b => b.ToString("X2")));
                    TxtMAC.Text = $"🔌 MAC-адрес: {macAddress}";
                }
                else
                {
                    TxtMAC.Text = "🔌 MAC-адрес: не доступен";
                }
                
                bool isUp = networkInterface.OperationalStatus == OperationalStatus.Up;
                TxtStatus.Text = $"🔗 Состояние: {(isUp ? "Подключено ✅" : "Отключено ❌")}";
                
                long speedInMbps = networkInterface.Speed / 1_000_000;
                TxtSpeed.Text = $"⚡ Скорость: {speedInMbps:N0} Мбит/с";
                
                TxtType.Text = $"🏷️ Тип: {GetInterfaceTypeName(networkInterface.NetworkInterfaceType)}";
            }
            catch (Exception ex)
            {
                TxtName.Text = $"Ошибка: {ex.Message}";
            }
        }

        private string GetInterfaceTypeName(NetworkInterfaceType type)
        {
            switch (type)
            {
                case NetworkInterfaceType.Ethernet:
                    return "Ethernet (проводное)";
                case NetworkInterfaceType.Wireless80211:
                    return "Wi-Fi (беспроводное)";
                case NetworkInterfaceType.Loopback:
                    return "Loopback (localhost)";
                case NetworkInterfaceType.Ppp:
                    return "PPP (VPN/DSL)";
                case NetworkInterfaceType.Tunnel:
                    return "Туннельный интерфейс";
                default:
                    return type.ToString();
            }
        }

        private async void BtnAnalyze_Click(object sender, RoutedEventArgs e)
        {
            BtnAnalyze.IsEnabled = false;
            BtnAnalyze.Content = "Анализирую...";
            
            try
            {
                string url = TxtUrl.Text.Trim();
                
                if (string.IsNullOrEmpty(url))
                {
                    MessageBox.Show("Введите URL для анализа", "Ошибка", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && 
                    !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    url = "https://" + url;
                }

                _urlHistory.Add(url);
                
                string result = await AnalyzeUrlAsync(url);
                TxtUrlResult.Text = result;
                
                TxtUrl.Text = "";
            }
            catch (Exception ex)
            {
                TxtUrlResult.Text = $"❌ Ошибка: {ex.Message}";
            }
            finally
            {
                BtnAnalyze.IsEnabled = true;
                BtnAnalyze.Content = "Анализировать";
            }
        }

        private async Task<string> AnalyzeUrlAsync(string url)
        {
            string result = "";
            
            try
            {
                Uri uri = new Uri(url);
                
                result += $"🔍 Анализ URL: {url}\n";
                result += $"━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n";
                result += $"📌 Схема (протокол): {uri.Scheme}\n";
                result += $"🏠 Хост: {uri.Host}\n";
                result += $"🔌 Порт: {uri.Port}\n";
                result += $"📁 Путь: {(string.IsNullOrEmpty(uri.AbsolutePath) ? "/" : uri.AbsolutePath)}\n";
                result += $"❓ Параметры запроса: {(string.IsNullOrEmpty(uri.Query) ? "нет" : uri.Query)}\n";
                result += $"#️⃣ Фрагмент: {(string.IsNullOrEmpty(uri.Fragment) ? "нет" : uri.Fragment)}\n";
                result += $"━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n";

                result += $"\n📡 Проверка доступности (ping)...\n";
                bool pingResult = await PingHostAsync(uri.Host);
                result += pingResult ? "✅ Хост доступен\n" : "❌ Хост недоступен (таймаут)\n";
                
                result += $"\n🌐 DNS информация:\n";
                try
                {
                    IPAddress[] addresses = await Dns.GetHostAddressesAsync(uri.Host);
                    foreach (IPAddress ip in addresses)
                    {
                        result += $"  • {ip}\n";
                    }
                }
                catch
                {
                    result += "  • Не удалось получить DNS записи\n";
                }
                
                result += $"\n━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━\n";
                result += $"📋 История проверок: {_urlHistory.Count} URL-адресов\n";
            }
            catch (UriFormatException)
            {
                result = "❌ Ошибка: Некорректный формат URL\n\n" +
                        "Примеры:\n" +
                        "• google.com\n" +
                        "• https://yandex.ru";
            }
            catch (Exception ex)
            {
                result = $"❌ Ошибка: {ex.Message}";
            }
            
            return result;
        }

        private async Task<bool> PingHostAsync(string host)
        {
            try
            {
                using (Ping ping = new Ping())
                {
                    PingReply reply = await ping.SendPingAsync(host, 3000);
                    return reply.Status == IPStatus.Success;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}