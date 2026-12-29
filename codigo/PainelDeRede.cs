// Painel de internet da barra: a conexao atual, a velocidade ao vivo e as redes Wi-Fi por perto.
using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace BarraLateral
{
    public class RedeWifi { public string Nome, Perfil; public byte[] Ssid; public int Sinal, Aut; public bool Senha, Ligada; public Guid Placa; }

    // Servico de Wi-Fi do Windows
    public static class Wifi
    {
        [StructLayout(LayoutKind.Sequential)] struct LIGAR { public int modo; [MarshalAs(UnmanagedType.LPWStr)] public string perfil; public IntPtr ssid, bssid; public int tipo; public uint flags; }
        [DllImport("wlanapi.dll")] static extern uint WlanOpenHandle(uint v, IntPtr r, out uint n, out IntPtr h);
        [DllImport("wlanapi.dll")] static extern uint WlanCloseHandle(IntPtr h, IntPtr r);
        [DllImport("wlanapi.dll")] static extern uint WlanEnumInterfaces(IntPtr h, IntPtr r, out IntPtr l);
        [DllImport("wlanapi.dll")] static extern uint WlanScan(IntPtr h, ref Guid g, IntPtr s, IntPtr i, IntPtr r);
        [DllImport("wlanapi.dll")] static extern uint WlanGetAvailableNetworkList(IntPtr h, ref Guid g, uint f, IntPtr r, out IntPtr l);
        [DllImport("wlanapi.dll")] static extern uint WlanConnect(IntPtr h, ref Guid g, ref LIGAR p, IntPtr r);
        [DllImport("wlanapi.dll")] static extern uint WlanDisconnect(IntPtr h, ref Guid g, IntPtr r);
        [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)] static extern uint WlanSetProfile(IntPtr h, ref Guid g, uint f, string xml, string seg, bool troca, IntPtr r, out uint motivo);
        [DllImport("wlanapi.dll", CharSet = CharSet.Unicode)] static extern uint WlanDeleteProfile(IntPtr h, ref Guid g, string nome, IntPtr r);
        [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr p);

        static uint Com(Func<IntPtr, uint> f) { IntPtr h; uint n, r; try { r = WlanOpenHandle(2, IntPtr.Zero, out n, out h); } catch (DllNotFoundException) { return 2; } if (r != 0) return r; try { return f(h); } finally { WlanCloseHandle(h, IntPtr.Zero); } }
        static List<Guid> Placas(IntPtr h) { List<Guid> l = new List<Guid>(); IntPtr p; if (WlanEnumInterfaces(h, IntPtr.Zero, out p) != 0) return l; int n = Marshal.ReadInt32(p); for (int i = 0; i < n; i++) l.Add((Guid)Marshal.PtrToStructure(new IntPtr(p.ToInt64() + 8 + i * 532L), typeof(Guid))); WlanFreeMemory(p); return l; }
        // null: este PC nao tem Wi-Fi, ou o servico esta desligado
        public static List<RedeWifi> Ler(bool procurar)
        {
            List<RedeWifi> tudo = null; Com(delegate(IntPtr h)
            {
                foreach (Guid z in Placas(h))
                {
                    Guid g = z; if (tudo == null) tudo = new List<RedeWifi>(); if (procurar) WlanScan(h, ref g, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); IntPtr p; if (WlanGetAvailableNetworkList(h, ref g, 0, IntPtr.Zero, out p) != 0) continue; int n = Marshal.ReadInt32(p);
                    for (int i = 0; i < n; i++)
                    {
                        IntPtr a = new IntPtr(p.ToInt64() + 8 + i * 628L); int t = Math.Max(0, Math.Min(32, Marshal.ReadInt32(a, 512))); if (t == 0) continue; RedeWifi r = new RedeWifi(); r.Placa = g; r.Ssid = new byte[t]; Marshal.Copy(new IntPtr(a.ToInt64() + 516), r.Ssid, 0, t); r.Nome = Encoding.UTF8.GetString(r.Ssid); r.Perfil = Marshal.PtrToStringUni(a);
                        r.Sinal = Marshal.ReadInt32(a, 604); r.Senha = Marshal.ReadInt32(a, 608) != 0; r.Aut = Marshal.ReadInt32(a, 612); r.Ligada = (Marshal.ReadInt32(a, 620) & 1) != 0; RedeWifi j = tudo.Find(delegate(RedeWifi q) { return q.Nome == r.Nome; }); if (j == null) tudo.Add(r); else { j.Ligada |= r.Ligada; j.Sinal = Math.Max(j.Sinal, r.Sinal); if (j.Perfil == "") j.Perfil = r.Perfil; }
                    }
                    WlanFreeMemory(p);
                }
                return 0;
            });
            if (tudo != null) tudo.Sort(delegate(RedeWifi a, RedeWifi b) { return a.Ligada != b.Ligada ? (a.Ligada ? -1 : 1) : (a.Perfil != "") != (b.Perfil != "") ? (a.Perfil != "" ? -1 : 1) : b.Sinal.CompareTo(a.Sinal); }); return tudo;
        }
        public static bool SoWindows(RedeWifi r) { return r.Senha && r.Perfil == "" && r.Aut != 4 && r.Aut != 7 && r.Aut != 9; } // redes de empresa pedem usuario: quem cuida e o Windows
        // Devolve null se conectou, ou o motivo
        public static string Conectar(RedeWifi r, string senha)
        {
            bool novo = r.Perfil == ""; uint e = Com(delegate(IntPtr h)
            {
                Guid g = r.Placa; if (novo)
                {
                    string nome = SecurityElement.Escape(r.Nome), hex = BitConverter.ToString(r.Ssid).Replace("-", ""), aut = !r.Senha ? "open" : r.Aut == 4 ? "WPAPSK" : r.Aut == 9 ? "WPA3SAE" : "WPA2PSK";
                    string xml = "<?xml version=\"1.0\"?><WLANProfile xmlns=\"http://www.microsoft.com/networking/WLAN/profile/v1\"><name>" + nome + "</name><SSIDConfig><SSID><hex>" + hex + "</hex><name>" + nome + "</name></SSID></SSIDConfig><connectionType>ESS</connectionType><connectionMode>" + (r.Senha ? "auto" : "manual") + "</connectionMode><MSM><security><authEncryption><authentication>" + aut + "</authentication><encryption>" + (r.Senha ? "AES" : "none") + "</encryption><useOneX>false</useOneX></authEncryption>" + (r.Senha ? "<sharedKey><keyType>passPhrase</keyType><protected>false</protected><keyMaterial>" + SecurityElement.Escape(senha) + "</keyMaterial></sharedKey>" : "") + "</security></MSM></WLANProfile>";
                    uint m, k = WlanSetProfile(h, ref g, 0, xml, null, true, IntPtr.Zero, out m); if (k == 5) k = WlanSetProfile(h, ref g, 2, xml, null, true, IntPtr.Zero, out m); if (k != 0) return k;
                }
                LIGAR p = new LIGAR(); p.perfil = novo ? r.Nome : r.Perfil; p.tipo = 3; return WlanConnect(h, ref g, ref p, IntPtr.Zero);
            });
            if (e != 0) return e == 1206 ? "O Windows não aceitou essa senha." : "Não consegui conectar (erro " + e + ").";
            for (int i = 0; i < 24; i++) { Thread.Sleep(500); List<RedeWifi> l = Ler(false); if (l != null && l.Exists(delegate(RedeWifi q) { return q.Ligada && q.Nome == r.Nome; })) return null; }
            if (novo) Com(delegate(IntPtr h) { Guid g = r.Placa; return WlanDeleteProfile(h, ref g, r.Nome, IntPtr.Zero); }); // nao deixa guardada uma senha que nao serviu
            return r.Senha ? "Não conectou. Confira a senha e o sinal." : "Não conectou. O sinal pode estar fraco.";
        }
        public static void Sair(RedeWifi r) { Com(delegate(IntPtr h) { Guid g = r.Placa; return WlanDisconnect(h, ref g, IntPtr.Zero); }); }
    }

    public static class PainelRede
    {
        static NetworkInterface Atual()
        {
            NetworkInterface melhor = null; int nota = -1; foreach (NetworkInterface n in NetworkInterface.GetAllNetworkInterfaces()) try
                {
                    if (n.OperationalStatus != OperationalStatus.Up || n.NetworkInterfaceType == NetworkInterfaceType.Loopback || n.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue; IPInterfaceProperties p = n.GetIPProperties(); bool g = false; foreach (GatewayIPAddressInformation a in p.GatewayAddresses) g |= a.Address.AddressFamily == AddressFamily.InterNetwork && a.Address.ToString() != "0.0.0.0"; if (!g) continue;
                    int k = n.NetworkInterfaceType == NetworkInterfaceType.Ethernet ? 2 : n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 3 : 1; string d = n.Description.ToLowerInvariant(); if (d.Contains("virtual") || d.Contains("hyper-v") || d.Contains("vmware")) k = 0; if (k > nota) { nota = k; melhor = n; }
                }
                catch (NetworkInformationException) { } return melhor;
        }
        static string Ip(NetworkInterface n) { foreach (UnicastIPAddressInformation a in n.GetIPProperties().UnicastAddresses) if (a.Address.AddressFamily == AddressFamily.InterNetwork) return a.Address.ToString(); return ""; }
        static string Taxa(double b) { return b >= 1048576 ? (b / 1048576).ToString("0.0") + " MB/s" : (b / 1024).ToString("0") + " KB/s"; }
        static string Veloz(long v) { return v <= 0 ? "" : v >= 1000000000 ? (v / 1e9).ToString("0.#") + " Gbps" : (v / 1000000) + " Mbps"; }

        public static void Montar(Painel p)
        {
            StackPanel eu = p.Corpo; eu.Children.Add(Ui.Titulo("Internet", 0)); Border cartao = new Border(); cartao.CornerRadius = new CornerRadius(18); cartao.Background = Tema.B(Tema.Pilula); cartao.Padding = new Thickness(14, 12, 14, 12); StackPanel c = new StackPanel(); cartao.Child = c; eu.Children.Add(cartao);
            DockPanel d = new DockPanel(); Border bola = new Border(); bola.Width = bola.Height = 42; bola.CornerRadius = new CornerRadius(21); bola.Background = Tema.B(Tema.Ac); bola.Margin = new Thickness(0, 0, 12, 0); System.Windows.Documents.TextElement.SetForeground(bola, Tema.B(Tema.On)); DockPanel.SetDock(bola, Dock.Left); d.Children.Add(bola); StackPanel nomes = new StackPanel(); nomes.VerticalAlignment = VerticalAlignment.Center; TextBlock nome = Ui.Rotulo("Lendo...", 15.5), info = Ui.Rotulo("", 12.5); nome.FontWeight = FontWeights.SemiBold; nome.Foreground = Tema.B(Tema.Tinta); info.Foreground = Tema.B(Tema.Fraca); nomes.Children.Add(nome); nomes.Children.Add(info); d.Children.Add(nomes); c.Children.Add(d);
            Grid taxas = new Grid(); taxas.Margin = new Thickness(0, 12, 0, 0); taxas.ColumnDefinitions.Add(new ColumnDefinition()); taxas.ColumnDefinitions.Add(new ColumnDefinition()); TextBlock desce = Ui.Rotulo("0 KB/s", 13.5), sobe = Ui.Rotulo("0 KB/s", 13.5); int col = 0; foreach (TextBlock t in new[] { desce, sobe }) { StackPanel s = new StackPanel(); s.Orientation = Orientation.Horizontal; FrameworkElement i = Icones.Traco("up", 14); i.RenderTransformOrigin = new Point(.5, .5); if (col == 0) i.RenderTransform = new RotateTransform(180); i.Margin = new Thickness(0, 0, 7, 0); i.VerticalAlignment = VerticalAlignment.Center; s.Children.Add(i); t.Foreground = Tema.B(Tema.Tinta); s.Children.Add(t); System.Windows.Documents.TextElement.SetForeground(s, Tema.B(Tema.Ac)); Grid.SetColumn(s, col++); taxas.Children.Add(s); } c.Children.Add(taxas);
            StackPanel wifi = new StackPanel(); wifi.Margin = new Thickness(0, 6, 0, 0); eu.Children.Add(wifi); eu.Children.Add(Ui.Linha(Icones.Traco("engrenagem", 19), "Configurações de rede", delegate { p.Fechar(); Apps.Uri("ms-settings:network"); }));
            bool lendo = false, ocupado = false; int volta = 0; long antesD = -1, antesS = 0; DateTime quando = DateTime.Now; string marca = null; List<RedeWifi> redes = null; string aberta = null, recado = null, indo = null; Action desenhar = null; DispatcherTimer rel = new DispatcherTimer(); rel.Interval = TimeSpan.FromMilliseconds(1000);
            Action medir = delegate { if (p.Corpo != eu || !p.Aberto) return; eu.InvalidateMeasure(); eu.UpdateLayout(); p.Medir(); };
            Action<RedeWifi, string> ligar = delegate(RedeWifi r, string senha) { if (ocupado) return; ocupado = true; indo = r.Nome; recado = null; aberta = null; desenhar(); ThreadPool.QueueUserWorkItem(delegate { string e; try { e = Wifi.Conectar(r, senha); } catch (Exception x) { Registro.Erro("wifi", x); e = "Não consegui conectar."; } List<RedeWifi> l = Wifi.Ler(false); p.Dispatcher.BeginInvoke(new Action(delegate { ocupado = false; indo = null; recado = e; redes = l; if (p.Corpo == eu) desenhar(); })); }); };
            desenhar = delegate
            {
                wifi.Children.Clear(); if (redes == null) { medir(); return; } TextBlock t = Ui.Texto("Redes Wi-Fi", 13, Tema.Apagada, true); t.Margin = new Thickness(4, 8, 0, 6); wifi.Children.Add(t); if (recado != null) { TextBlock a = Ui.Nota(recado); a.Foreground = Tema.B(Tema.Perigo); a.Margin = new Thickness(4, 0, 0, 6); wifi.Children.Add(a); } if (redes.Count == 0) wifi.Children.Add(Ui.Nota("Nenhuma rede por perto."));
                for (int i = 0; i < Math.Min(8, redes.Count); i++)
                {
                    RedeWifi r = redes[i]; DockPanel l = new DockPanel(); l.Margin = new Thickness(12, 0, 12, 0); FrameworkElement ic = Icones.Traco("wifi", 18); ic.Opacity = .35 + .65 * r.Sinal / 100; ic.Margin = new Thickness(0, 0, 12, 0); ic.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(ic, Dock.Left); l.Children.Add(ic);
                    if (r.Senha && !r.Ligada && r.Perfil == "") { FrameworkElement k = Icones.Traco("lock", 14); k.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(k, Dock.Right); l.Children.Add(k); } StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center; s.Children.Add(Ui.Rotulo(r.Nome, 14.5)); string sub = indo == r.Nome ? "Conectando..." : r.Ligada ? "Conectada. Clique para desconectar" : r.Perfil != "" ? "Salva" : null; if (sub != null) s.Children.Add(Ui.Rotulo(sub, 12)); l.Children.Add(s);
                    Botao b = new Botao(l, null, null); b.Height = sub != null ? 50 : 42; b.CornerRadius = new CornerRadius(14); b.Margin = new Thickness(0, 0, 0, 2); if (r.Ligada) { b.Fundo(Tema.Alto); b.Tom(Tema.Ac); }
                    b.Clique = delegate { if (ocupado) return; if (r.Ligada) { ThreadPool.QueueUserWorkItem(delegate { Wifi.Sair(r); Thread.Sleep(700); p.Dispatcher.BeginInvoke(new Action(delegate { volta = 0; })); }); return; } if (Wifi.SoWindows(r)) { p.Fechar(); Apps.Uri("ms-settings:network-wifi"); return; } if (r.Senha && r.Perfil == "") { aberta = aberta == r.Nome ? null : r.Nome; recado = null; desenhar(); } else ligar(r, null); }; wifi.Children.Add(b);
                    if (aberta != r.Nome) continue; Border cx = new Border(); cx.CornerRadius = new CornerRadius(12); cx.Background = Tema.B(Tema.Pilula); cx.Height = 42; cx.Margin = new Thickness(0, 2, 0, 8); PasswordBox q = new PasswordBox(); q.Background = Brushes.Transparent; q.BorderThickness = new Thickness(0); q.Foreground = Tema.B(Tema.Tinta); q.CaretBrush = Tema.B(Tema.Ac); q.FontSize = 15; q.VerticalContentAlignment = VerticalAlignment.Center; q.Margin = new Thickness(12, 0, 12, 0); cx.Child = q; q.ToolTip = "Senha da rede. Enter conecta";
                    q.KeyDown += delegate(object o, KeyEventArgs e) { if (e.Key == Key.Enter && q.Password.Length >= 8) { e.Handled = true; string z = q.Password; q.Clear(); ligar(r, z); } }; wifi.Children.Add(cx); TextBlock dica = Ui.Nota("Digite a senha e aperte Enter."); dica.Margin = new Thickness(4, 0, 0, 6); wifi.Children.Add(dica); p.Dispatcher.BeginInvoke(new Action(delegate { q.Focus(); }), DispatcherPriority.Input);
                }
                medir();
            };
            Action ler = delegate
            {
                if (lendo) return; lendo = true; int v = volta++; ThreadPool.QueueUserWorkItem(delegate
                {
                    NetworkInterface n = null; string titulo = "Sem internet", sub = "Verifique o cabo ou escolha uma rede"; long bd = 0, bs = 0; bool sem = false; List<RedeWifi> l = redes; try { if (v % 6 == 0) l = Wifi.Ler(v % 18 == 0); n = Atual(); if (n != null) { sem = n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211; RedeWifi a = l == null ? null : l.Find(delegate(RedeWifi q) { return q.Ligada; }); titulo = sem ? (a != null ? a.Nome : "Wi-Fi") : "Rede a cabo"; string ve = Veloz(n.Speed); sub = "Conectado" + (ve == "" ? "" : "  ·  " + ve) + "  ·  " + Ip(n); IPv4InterfaceStatistics e = n.GetIPv4Statistics(); bd = e.BytesReceived; bs = e.BytesSent; } } catch (Exception x) { Registro.Erro("rede", x); }
                    p.Dispatcher.BeginInvoke(new Action(delegate
                    {
                        lendo = false; if (p.Corpo != eu) { rel.Stop(); return; } nome.Text = titulo; info.Text = sub; string ic = n == null ? "x" : sem ? "wifi" : "globe"; if (bola.Tag as string != ic) { bola.Tag = ic; FrameworkElement f = Icones.Traco(ic, 21); f.HorizontalAlignment = HorizontalAlignment.Center; f.VerticalAlignment = VerticalAlignment.Center; bola.Child = f; }
                        double s = (DateTime.Now - quando).TotalSeconds; quando = DateTime.Now; if (antesD >= 0 && s > .2 && bd >= antesD) { desce.Text = Taxa((bd - antesD) / s); sobe.Text = Taxa(Math.Max(0, bs - antesS) / s); } antesD = n == null ? -1 : bd; antesS = bs;
                        if (ocupado || aberta != null) return; string m = ""; if (l == null) m = "-"; else foreach (RedeWifi r in l) m += r.Nome + r.Ligada + r.Perfil + r.Sinal / 20 + "|"; if (m == marca) return; marca = m; redes = l; desenhar();
                    }));
                });
            };
            rel.Tick += delegate { if (p.Corpo != eu || !p.Aberto) { rel.Stop(); return; } ler(); }; rel.Start(); ler();
        }
    }
}
