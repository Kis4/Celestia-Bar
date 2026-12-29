// Arrastar icones para a Celestia Bar: da setinha dos aplicativos em segundo plano e da propria barra do Windows.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace BarraLateral
{
    // Icone de outro programa posto na barra. Aparece enquanto o programa esta aberto
    [DataContract] public class Vivo { [DataMember] public string Chave; [DataMember] public string Nome; }

    // O icone que acompanha o mouse. Funciona tambem quando o arrasto comecou na janela de outro programa
    public static class Arrastador
    {
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
        static Window w; static DispatcherTimer t; static Image im; static TextBlock tx; static Border cx; static IntPtr h;
        public static bool Ativo { get { return t != null; } }
        public static bool Apertado { get { return (NatJ.GetAsyncKeyState(GetSystemMetrics(23) != 0 ? 2 : 1) & 0x8000) != 0; } }

        // Comeca a arrastar quando o botao e puxado; um clique normal continua sendo clique
        public static void DoBotao(Botao b, Action comeca)
        {
            Point o = new Point(); bool sim = false; b.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { sim = true; o = e.GetPosition(b); };
            b.PreviewMouseMove += delegate(object s, MouseEventArgs e) { if (!sim) return; if (e.LeftButton != MouseButtonState.Pressed) { sim = false; return; } Vector v = e.GetPosition(b) - o; if (v.Length < 10) return; sim = false; if (b.IsMouseCaptured) b.ReleaseMouseCapture(); e.Handled = true; comeca(); };
        }
        public static void Comecar(Barra b, ImageSource icone, string dica, Action<POINT> solta)
        {
            Parar(); if (w == null)
            {
                w = new Window(); w.WindowStyle = WindowStyle.None; w.ResizeMode = ResizeMode.NoResize; w.AllowsTransparency = true; w.Background = Brushes.Transparent; w.ShowInTaskbar = w.ShowActivated = false; w.Topmost = true; w.IsHitTestVisible = false; w.Title = "Arrastar"; w.SizeToContent = SizeToContent.WidthAndHeight; w.Left = -4000; w.Top = 0;
                StackPanel s = new StackPanel(); s.Orientation = Orientation.Horizontal; im = new Image(); im.Width = im.Height = 26; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); s.Children.Add(im); tx = new TextBlock(); tx.FontSize = 14; tx.VerticalAlignment = VerticalAlignment.Center; tx.Margin = new Thickness(10, 0, 4, 0); s.Children.Add(tx); cx = new Border(); cx.CornerRadius = new CornerRadius(12); cx.Padding = new Thickness(9, 7, 9, 7); cx.Child = s; w.Content = cx;
                h = new WindowInteropHelper(w).EnsureHandle(); Nat.Estilo(h, Nat.TOOLWINDOW | Nat.NOACTIVATE | Nat.TRANSPARENT);
            }
            im.Source = icone; im.Visibility = icone == null ? Visibility.Collapsed : Visibility.Visible; tx.Text = dica; tx.FontFamily = Tema.Fonte; tx.Foreground = Tema.B(Tema.Tinta); cx.Background = Tema.B(Tema.Fundo); cx.BorderBrush = Tema.B(Tema.Ac); w.Show(); bool sobre = false; Action anda = delegate
            {
                POINT p; NatJ.GetCursorPos(out p); Nat.SetWindowPos(h, new IntPtr(-1), p.X + 14, p.Y - 46, 0, 0, 0x4011); bool q = b.Embaixo(p); if (q != sobre) { sobre = q; tx.Text = q ? "Pode soltar" : dica; cx.BorderThickness = new Thickness(q ? 2 : 0); cx.Padding = new Thickness(q ? 7 : 9, q ? 5 : 7, q ? 7 : 9, q ? 5 : 7); }
            }; cx.BorderThickness = new Thickness(0); cx.Padding = new Thickness(9, 7, 9, 7); anda();
            t = new DispatcherTimer(DispatcherPriority.Input); t.Interval = TimeSpan.FromMilliseconds(12); t.Tick += delegate { anda(); if ((NatJ.GetAsyncKeyState(0x1B) & 0x8000) != 0) { Parar(); return; } if (Apertado) return; POINT p; NatJ.GetCursorPos(out p); Parar(); if (b.Embaixo(p)) solta(p); }; t.Start();
        }
        public static void Parar() { if (t != null) { t.Stop(); t = null; } if (w != null) { w.Hide(); im.Source = null; } }
    }

    // Observa a barra do Windows enquanto ela esta a vista. Quando um icone e puxado para fora dela, ele passa a acompanhar o mouse
    public static class PuxarDoWindows
    {
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
        [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
        static string Classe(IntPtr h) { StringBuilder s = new StringBuilder(96); Nat.GetClassName(h, s, 96); return s.ToString(); }
        static bool DaBarra(IntPtr h) { string c = Classe(GetAncestor(h, 2)); return c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd" || c == "NotifyIconOverflowWindow" || c == "TopLevelWindowForOverflowXamlIsland"; }
        static volatile bool ligado; static int vez;
        public static void Ligar(Barra b) { if (ligado) return; ligado = true; int eu = ++vez; Thread t = new Thread(delegate() { Medidor.Fio("arrastar da barra do Windows"); while (ligado && eu == vez) try { Olhar(b); } catch (Exception e) { Registro.Erro("arrastar da barra do Windows", e); Thread.Sleep(3000); } }); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.SetApartmentState(ApartmentState.MTA); t.Start(); }
        public static void Desligar() { ligado = false; }

        class Alvo { public IconeFundo Icone; public string Nome, Id; public bool Arquivo; public ImageSource Imagem; }
        static void Olhar(Barra b)
        {
            if (!BarraWindows.AVista || Cheia.Agora) { Thread.Sleep(500); return; } POINT p; NatJ.GetCursorPos(out p); IntPtr j = WindowFromPoint(p); if (!DaBarra(j)) { Thread.Sleep(120); return; } if (!Arrastador.Apertado) { Thread.Sleep(20); return; }
            // Apertou em cima da barra do Windows: descobre em que icone, enquanto espera o mouse sair dela
            Alvo a = null; bool pronto = false; ManualResetEvent ok = new ManualResetEvent(false); ThreadPool.QueueUserWorkItem(delegate { try { a = Quem(j, p); } catch (Exception e) { Registro.Erro("icone da barra do Windows", e); } pronto = true; ok.Set(); });
            while (Arrastador.Apertado) { Thread.Sleep(15); POINT q; NatJ.GetCursorPos(out q); if (Math.Abs(q.X - p.X) + Math.Abs(q.Y - p.Y) < 14 || DaBarra(WindowFromPoint(q))) continue; if (!pronto && !ok.WaitOne(1500) || a == null) break; Alvo x = a; b.Dispatcher.BeginInvoke(new Action(delegate { Levar(b, x); })); break; }
            while (Arrastador.Apertado) Thread.Sleep(30);
        }
        static void Levar(Barra b, Alvo a)
        {
            if (!Arrastador.Apertado) return; Arrastador.Comecar(b, a.Imagem, "Solte na Celestia Bar", delegate(POINT p)
            {
                if (a.Icone != null) b.PorVivo(a.Icone.Chave, a.Icone.Nome, p); else b.FixarEm(a.Nome, a.Id, a.Arquivo, p); if (Classe(Nat.GetForegroundWindow()) == "Windows.UI.Core.CoreWindow") Nat.Teclas(0x1B); // puxar para cima abre a lista do programa no Windows
            });
        }
        static Alvo Quem(IntPtr j, POINT p)
        {
            Alvo a = new Alvo(); string c = Classe(j), pai = Classe(GetParent(j)); if (c == "ToolbarWindow32" && (pai == "SysPager" || pai == "NotifyIconOverflowWindow")) { a.Icone = SegundoPlano.NoPonto(j, p); if (a.Icone == null) return null; a.Imagem = a.Icone.Imagem; return a; }
            string id, nome; if (!Perguntar(p, out id, out nome)) return null; if (id.StartsWith("Appid: ")) id = id.Substring(7); Janela aberta = null; AppInfo app = id == "" ? null : Apps.Lista.Find(delegate(AppInfo x) { return string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase); });
            if (app == null) foreach (Janela x in Midia.Abertas) if (id != "" && string.Equals(x.AppId, id, StringComparison.OrdinalIgnoreCase) || x.Titulo.Length > 2 && nome.StartsWith(x.Titulo, StringComparison.CurrentCultureIgnoreCase)) { aberta = x; break; }
            // o Windows escreve "Discord - 1 janela em execucao": vale o aplicativo de nome mais comprido que combine com o comeco
            if (app == null && aberta == null) foreach (AppInfo x in Apps.Lista) if (nome.StartsWith(x.Nome, StringComparison.CurrentCultureIgnoreCase) && (nome.Length == x.Nome.Length || !char.IsLetterOrDigit(nome[x.Nome.Length])) && (app == null || x.Nome.Length > app.Nome.Length)) app = x;
            if (app != null) { a.Nome = app.Nome; a.Id = app.Id; a.Arquivo = app.Arquivo; } else if (aberta != null) { if (!Barra.ComoFixar(aberta, out a.Id, out a.Arquivo)) return null; a.Nome = Barra.NomeDe(aberta); } else { Registro.Nota("bandeja.txt", "icone da barra do Windows sem aplicativo conhecido"); return null; }
            a.Imagem = a.Arquivo ? Apps.IconeAgora(a.Id) : Apps.IconeAgora("shell:AppsFolder\\" + a.Id); return a;
        }
        // Pergunta ao Windows o que ha nesse ponto (a mesma via dos leitores de tela). So carrega essa parte do sistema quando alguem arrasta
        static bool Perguntar(POINT p, out string id, out string nome)
        {
            id = nome = ""; Type t = Assembly.Load("UIAutomationClient, Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35").GetType("System.Windows.Automation.AutomationElement"); object e = t.GetMethod("FromPoint").Invoke(null, new object[] { new Point(p.X, p.Y) }); if (e == null) return false;
            object info = t.GetProperty("Current").GetValue(e, null); Type ti = info.GetType(); id = ti.GetProperty("AutomationId").GetValue(info, null) as string ?? ""; nome = ti.GetProperty("Name").GetValue(info, null) as string ?? ""; return id != "" || nome != "";
        }
    }
}
