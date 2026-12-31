// Widgets que chegaram na 11.8: relogios novos, semana, cronometro, som, volume, clima compacto, sol, atalhos, bateria, agua, habitos, texto, frase e dado.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace BarraLateral
{
    // Barras que sobem e descem com o som do PC
    public class BarrasSom : FrameworkElement, IDanca
    {
        const int N = 28; readonly double[] v = new double[N]; readonly Brush cor; double forca; bool vivo;
        public BarrasSom(Color c) { cor = Tema.B(c); cor.Freeze(); IsHitTestVisible = false; }
        public void Quadro(double t, double som, bool tocando)
        {
            if (!tocando && !vivo) return; forca += ((tocando ? som : 0) - forca) * .3; double maior = 0;
            for (int i = 0; i < N; i++) { double m = 1 - Math.Abs(i * 2.0 / (N - 1) - 1) * .55, alvo = forca * m * (.3 + .7 * Math.Abs(Math.Sin(i * .9 + t * 3.1) * Math.Cos(i * 1.7 - t * 2.3))); v[i] += (alvo - v[i]) * .4; maior = Math.Max(maior, v[i]); } vivo = tocando || maior > .01; InvalidateVisual();
        }
        protected override void OnRender(DrawingContext d) { double p = ActualWidth / N, w = p * .62; for (int i = 0; i < N; i++) { double h = Math.Max(w, Math.Min(1, v[i]) * ActualHeight); d.DrawRoundedRectangle(cor, null, new Rect(i * p + (p - w) / 2, (ActualHeight - h) / 2, w, h), w / 2, w / 2); } }
    }

    public partial class Widget
    {
        FrameworkElement MontarMais()
        {
            switch (C.Tipo)
            {
                case "video": return Filme(); case "cartoes": return Cartoes(); case "empe": return EmPe(); case "extenso": return Extenso(); case "aneis": return Aneis(); case "semana": return Semana(); case "cronometro": return Cronometro(); case "ondas": return Ondas(); case "faixa": return FaixaDeMusica(); case "volume": return VolumeDoPc();
                case "temperatura": return Temperatura(); case "sol": return NascerDoSol(); case "atalhos": return AtalhosFixados(); case "bateria": return Pilha1(); case "agua": return Agua(); case "habito": return Habito(); case "texto": return TextoLivre(); case "frase": return FraseDoDia(); case "dado": return Dado1(); default: return new Border();
            }
        }
        static StackPanel Lado() { StackPanel s = new StackPanel(); s.Orientation = Orientation.Horizontal; return s; }
        static T Centro<T>(T e) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Center; e.VerticalAlignment = VerticalAlignment.Center; return e; }
        Botao Redondo(string icone, double t, Action a) { FrameworkElement i = Icones.Traco(icone, t * .46); Centro(i); Botao b = new Botao(i, null, a); b.Width = b.Height = t; b.CornerRadius = new CornerRadius(t / 2); b.Tom(ac); return b; }
        static string Horas(DateTime n) { return n.ToString(Tema.C.Relogio12 ? "h:mm" : "HH:mm"); }

        // ---------- Relogios ----------
        FrameworkElement Cartoes()
        {
            StackPanel s = Lado(); TextBlock[] t = new TextBlock[4]; ScaleTransform[] z = new ScaleTransform[4];
            for (int i = 0; i < 4; i++)
            {
                if (i == 2) { TextBlock p = Txt(44, ac, true); p.Text = ":"; p.VerticalAlignment = VerticalAlignment.Center; p.Margin = new Thickness(8, 0, 8, 6); s.Children.Add(p); }
                Border b = new Border(); b.Width = 58; b.Height = 82; b.CornerRadius = new CornerRadius(12); b.Background = Tema.B(alto); if (i % 2 == 1) b.Margin = new Thickness(6, 0, 0, 0); Grid g = new Grid(); t[i] = Centro(Txt(54, tinta, true)); g.Children.Add(t[i]); Border risco = new Border(); risco.Height = 2; risco.VerticalAlignment = VerticalAlignment.Center; risco.Background = Tema.B(C.SemFundo ? Tema.Fundo : Tema.Mix(Tema.Fundo, 60, alto)); g.Children.Add(risco); b.Child = g; b.RenderTransformOrigin = new Point(.5, .5); b.RenderTransform = z[i] = new ScaleTransform(1, 1); s.Children.Add(b);
            }
            cada = 60; passar = delegate { DateTime n = DateTime.Now; string h = n.ToString(Tema.C.Relogio12 ? "hhmm" : "HHmm"); for (int i = 0; i < 4; i++) { string d = h[i].ToString(); if (t[i].Text == d) continue; bool nasceu = t[i].Text == ""; TextBlock x = t[i]; ScaleTransform e = z[i]; if (nasceu || !Tema.C.Animar) { x.Text = d; continue; } Animar(e, ScaleTransform.ScaleYProperty, 1, 0, 140, delegate { x.Text = d; Animar(e, ScaleTransform.ScaleYProperty, 0, 1, 180, null); }); } }; return s;
        }
        FrameworkElement EmPe()
        {
            StackPanel s = Pilha(0); TextBlock h = Txt(92, tinta, true), m = Txt(92, ac, true), d = Txt(15, fraca, false); foreach (TextBlock t in new[] { h, m, d }) { t.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(t); } foreach (TextBlock t in new[] { h, m }) { t.LineHeight = 86; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; } d.Margin = new Thickness(0, 8, 0, 0);
            cada = 60; passar = delegate { DateTime n = DateTime.Now; Por(h, n.ToString(Tema.C.Relogio12 ? "hh" : "HH")); Por(m, n.ToString("mm")); Por(d, n.ToString("ddd", PT).TrimEnd('.') + ", " + n.ToString("d 'de' MMM", PT).TrimEnd('.')); }; return s;
        }
        static readonly string[] UNS = { "zero", "um", "dois", "três", "quatro", "cinco", "seis", "sete", "oito", "nove", "dez", "onze", "doze", "treze", "quatorze", "quinze", "dezesseis", "dezessete", "dezoito", "dezenove" }, DEZ = { "", "", "vinte", "trinta", "quarenta", "cinquenta" };
        static string Numero(int n) { return n < 20 ? UNS[n] : DEZ[n / 10] + (n % 10 == 0 ? "" : " e " + UNS[n % 10]); }
        public static string HoraFalada(DateTime n)
        {
            int h = n.Hour, m = n.Minute; string q = h == 0 ? "meia-noite" : h == 12 ? "meio-dia" : null, um = q; if (q == null) { int k = h % 12; um = k == 1 ? "uma" : k == 2 ? "duas" : Numero(k); }
            bool so = q != null || h % 12 == 1; string f = (so ? "É " : "São ") + um; if (m == 0) return f + (q != null ? "" : h % 12 == 1 ? " hora" : " horas"); return f + " e " + (m == 30 ? "meia" : Numero(m));
        }
        FrameworkElement Extenso() { StackPanel s = Pilha(300); TextBlock a = Ui.Texto("", 34, ac, true), d = Txt(15, fraca, false); a.LineHeight = 40; s.Children.Add(a); Por(s, d, 8); cada = 60; passar = delegate { DateTime n = DateTime.Now; Por(a, HoraFalada(n)); Por(d, Maiuscula(n.ToString("dddd, d 'de' MMMM", PT))); }; return s; }
        FrameworkElement Aneis()
        {
            Grid g = new Grid(); g.Width = g.Height = 190; Anel[] a = new Anel[3]; Color[] cs = { ac, Tema.Mix(ac, 62, tinta), tinta }; for (int i = 0; i < 3; i++) { a[i] = new Anel(11, alto, cs[i]); a[i].Margin = new Thickness(i * 16); g.Children.Add(a[i]); } TextBlock t = Centro(Txt(24, tinta, true)); g.Children.Add(t); cada = 1;
            passar = delegate { DateTime n = DateTime.Now; a[0].SetValue(Anel.ValorProperty, (n.Hour % 12 + n.Minute / 60.0) / 12); a[1].SetValue(Anel.ValorProperty, (n.Minute + n.Second / 60.0) / 60); a[2].SetValue(Anel.ValorProperty, n.Second / 60.0); Por(t, Horas(n)); }; return g;
        }
        FrameworkElement Semana()
        {
            StackPanel s = Lado(); DateTime visto = DateTime.MinValue; cada = 60; passar = delegate
            {
                DateTime h = DateTime.Today; if (visto == h) return; visto = h; s.Children.Clear(); DateTime ini = h.AddDays(-(int)h.DayOfWeek); for (int i = 0; i < 7; i++) { DateTime d = ini.AddDays(i); bool e = d == h; Border b = new Border(); b.Width = 44; b.Height = 66; b.CornerRadius = new CornerRadius(14); b.Margin = new Thickness(i == 0 ? 0 : 5, 0, 0, 0); b.Background = Tema.B(e ? ac : alto); Color k = e ? (C.Destaque && !C.SemFundo ? Tema.Ac : Tema.On) : tinta; StackPanel q = Pilha(0); q.VerticalAlignment = VerticalAlignment.Center; TextBlock a = Txt(12.5, e ? k : fraca, false), n = Txt(19, k, true); a.Text = d.ToString("ddd", PT).TrimEnd('.'); n.Text = d.Day.ToString(); a.HorizontalAlignment = n.HorizontalAlignment = HorizontalAlignment.Center; q.Children.Add(a); q.Children.Add(n); b.Child = q; s.Children.Add(b); }
            }; return s;
        }
        // Como a contagem do foco, o tempo fica fora da janela
        class Corrida { public DateTime De; public TimeSpan Ja; public bool Anda; public TimeSpan Agora { get { return Anda ? Ja + (DateTime.UtcNow - De) : Ja; } } } static readonly Dictionary<string, Corrida> corridas = new Dictionary<string, Corrida>();
        FrameworkElement Cronometro()
        {
            Corrida q; if (!corridas.TryGetValue(C.Id ?? "", out q)) corridas[C.Id ?? ""] = q = new Corrida(); StackPanel s = Pilha(0); s.MinWidth = 210; TextBlock t = Txt(46, tinta, true); t.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(t); StackPanel l = Lado(); l.HorizontalAlignment = HorizontalAlignment.Center; l.Margin = new Thickness(0, 8, 0, 0); s.Children.Add(l); Botao go = null; Action bt = delegate { go.Child = Centro(Icones.Traco(q.Anda ? "pausa" : "tocar", 18)); cada = q.Anda ? 1 : 0; };
            passar = delegate { TimeSpan a = q.Agora; Por(t, (a.TotalHours >= 1 ? (int)a.TotalHours + ":" + a.Minutes.ToString("00") : a.Minutes.ToString()) + ":" + a.Seconds.ToString("00")); };
            go = Redondo("tocar", 42, delegate { if (q.Anda) { q.Ja = q.Agora; q.Anda = false; } else { q.De = DateTime.UtcNow; q.Anda = true; } bt(); passar(); Widgets.Refrescar(); }); Botao z = Redondo("redo", 42, delegate { q.Anda = false; q.Ja = TimeSpan.Zero; bt(); passar(); }); z.Margin = new Thickness(8, 0, 0, 0); l.Children.Add(go); l.Children.Add(z); bt(); return s;
        }

        // ---------- Som ----------
        FrameworkElement Ondas() { BarrasSom b = new BarrasSom(ac); b.Width = 300; b.Height = 84; Dancarino(new List<IDanca> { b }, null); return b; }
        FrameworkElement FaixaDeMusica()
        {
            DockPanel d = new DockPanel(); d.Width = 300; Border capa, cb = Topo.Capa(46, 12, out capa); DockPanel.SetDock(cb, Dock.Left); d.Children.Add(cb); Botao p = Redondo("tocar", 38, delegate { Midia.Comando("TryTogglePlayPauseAsync"); }), x = Redondo("depois", 38, delegate { Midia.Comando("TrySkipNextAsync"); }); DockPanel.SetDock(x, Dock.Right); DockPanel.SetDock(p, Dock.Right); d.Children.Add(x); d.Children.Add(p); StackPanel s = Pilha(0); s.VerticalAlignment = VerticalAlignment.Center; s.Margin = new Thickness(12, 0, 8, 0); TextBlock t = Txt(15, tinta, true), a = Txt(13, fraca, false); s.Children.Add(t); s.Children.Add(a); d.Children.Add(s); string visto = null;
            Action<Musica> pinta = delegate(Musica m) { Por(t, m.Tem ? m.Titulo : "Nada tocando"); Por(a, m.Tem ? (m.Artista == "" ? m.Fonte : m.Artista) : "Só músicas aparecem aqui"); p.Visibility = x.Visibility = m.Tem ? Visibility.Visible : Visibility.Collapsed; Topo.PorCapa(capa, m.Capa); string k = m.Tocando ? "pausa" : "tocar"; if (k != visto) { visto = k; p.Child = Centro(Icones.Traco(k, 17)); } }; pinta(Midia.Agora); Midia.Ouvir(this, delegate(Musica m) { Dispatcher.BeginInvoke(new Action(delegate { if (!fim) pinta(m); })); }, true); return d;
        }
        FrameworkElement VolumeDoPc()
        {
            DockPanel d = new DockPanel(); d.Width = 260; Botao m = null; TextBlock n = Txt(16, tinta, true); n.Width = 48; n.TextAlignment = TextAlignment.Right; n.VerticalAlignment = VerticalAlignment.Center; double v = 0; bool mudo = false, tem = false; Grid vaga = new Grid(); vaga.Margin = new Thickness(10, 0, 8, 0); Regua r = null; Action nova = delegate { vaga.Children.Clear(); r = new Regua(v, delegate(double q) { v = q; mudo = false; n.Text = Math.Round(q * 100) + "%"; System.Threading.ThreadPool.QueueUserWorkItem(delegate { Som.Volume(q); }); }); r.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; }; vaga.Children.Add(r); };
            Action mostra = delegate { n.Text = tem ? mudo ? "mudo" : Math.Round(v * 100) + "%" : "--"; m.Child = Centro(Icones.Traco(mudo ? "mute" : "vol", 18)); }; m = Redondo("vol", 38, delegate { mudo = !mudo; bool k = mudo; mostra(); System.Threading.ThreadPool.QueueUserWorkItem(delegate { Som.Mudo(0, k); }); }); DockPanel.SetDock(m, Dock.Left); DockPanel.SetDock(n, Dock.Right); d.Children.Add(m); d.Children.Add(n); d.Children.Add(vaga); nova(); mostra(); cada = 2; bool lendo = false;
            passar = delegate { if (lendo || r.IsMouseCaptured) return; lendo = true; System.Threading.ThreadPool.QueueUserWorkItem(delegate { double a; bool b, ok = Som.Ler(0, out a, out b); Dispatcher.BeginInvoke(new Action(delegate { lendo = false; if (fim || r.IsMouseCaptured || C.Tipo != "volume") return; bool mudou = !tem || Math.Abs(a - v) > .004; if (!ok || !mudou && b == mudo) return; tem = true; v = a; mudo = b; if (mudou) nova(); mostra(); })); }); }; return d;
        }

        // ---------- Clima e sol ----------
        FrameworkElement Temperatura()
        {
            StackPanel s = Lado(); Action pinta = delegate { s.Children.Clear(); OmTudo a = Clima.Atual; if (a == null || a.current == null) { TextBlock v = Txt(15, fraca, false); v.Text = Clima.TemCidade ? "Buscando o clima..." : "Escolha sua cidade no Painel rápido"; s.Children.Add(v); return; } s.Children.Add(Topo.Tr(Clima.Icone(a.current.weather_code, a.current.is_day == 1), 40, ac)); TextBlock g = Txt(34, tinta, true); g.Text = Math.Round(a.current.temperature_2m) + "°"; g.Margin = new Thickness(12, 0, 0, 0); g.VerticalAlignment = VerticalAlignment.Center; s.Children.Add(g); StackPanel q = Pilha(0); q.VerticalAlignment = VerticalAlignment.Center; q.Margin = new Thickness(14, 0, 0, 0); TextBlock n = Txt(14, tinta, false), c = Txt(13, fraca, false); n.Text = Clima.Nome(a.current.weather_code); c.Text = "Sensação de " + Math.Round(a.current.apparent_temperature) + "°"; q.Children.Add(n); q.Children.Add(c); s.Children.Add(q); };
            pinta(); cada = 60; DateTime pediu = DateTime.MinValue; passar = delegate { if ((DateTime.Now - pediu).TotalMinutes < (Clima.Atual == null ? 1 : 20)) return; pediu = DateTime.Now; if (Clima.TemCidade) Clima.Atualizar(delegate { Dispatcher.BeginInvoke(new Action(delegate { if (!fim && C.Tipo == "temperatura") pinta(); })); }); }; return s;
        }
        // Formula da NOAA. Devolve minutos do dia em UTC; false onde o sol nao nasce ou nao se poe nesse dia
        public static bool Sol(DateTime dia, double lat, double lon, out double nasce, out double poe)
        {
            double g = 2 * Math.PI / 365 * (dia.DayOfYear - 1 + .5), eq = 229.18 * (.000075 + .001868 * Math.Cos(g) - .032077 * Math.Sin(g) - .014615 * Math.Cos(2 * g) - .040849 * Math.Sin(2 * g)), dec = .006918 - .399912 * Math.Cos(g) + .070257 * Math.Sin(g) - .006758 * Math.Cos(2 * g) + .000907 * Math.Sin(2 * g) - .002697 * Math.Cos(3 * g) + .00148 * Math.Sin(3 * g), r = lat * Math.PI / 180;
            double c = Math.Cos(90.833 * Math.PI / 180) / (Math.Cos(r) * Math.Cos(dec)) - Math.Tan(r) * Math.Tan(dec); nasce = poe = 0; if (double.IsNaN(c) || Math.Abs(c) > 1) return false; double h = Math.Acos(c) * 180 / Math.PI; nasce = 720 - 4 * (lon + h) - eq; poe = 720 - 4 * (lon - h) - eq; return true;
        }
        FrameworkElement NascerDoSol()
        {
            StackPanel s = Pilha(250); Canvas c = new Canvas(); c.Width = 250; c.Height = 92; c.ClipToBounds = true; Path arco = new Path(); arco.Stroke = Tema.B(alto); arco.StrokeThickness = 4; arco.StrokeStartLineCap = arco.StrokeEndLineCap = PenLineCap.Round; arco.Data = Geometry.Parse("M 15,86 A 110,72 0 0 1 235,86"); c.Children.Add(arco); Ellipse o = new Ellipse(); o.Width = o.Height = 24; o.Fill = Tema.B(ac); c.Children.Add(o); s.Children.Add(c); TextBlock a = Txt(16, tinta, true), b = Txt(16, tinta, true), d = Txt(14, fraca, false); DockPanel l = Pontas(a, b); l.Margin = new Thickness(0, 8, 0, 0); s.Children.Add(l); d.HorizontalAlignment = HorizontalAlignment.Center; Por(s, d, 4); cada = 60;
            passar = delegate
            {
                double n, p; DateTime h = DateTime.Now; if (!Clima.TemCidade) { o.Visibility = Visibility.Collapsed; Por(d, "Escolha sua cidade no Painel rápido"); return; } if (!Sol(h.Date, Tema.C.CidadeLat, Tema.C.CidadeLon, out n, out p)) { o.Visibility = Visibility.Collapsed; Por(d, "Hoje o sol não nasce ou não se põe"); return; }
                DateTime dn = DateTime.SpecifyKind(h.Date, DateTimeKind.Utc).AddMinutes(n).ToLocalTime(), dp = DateTime.SpecifyKind(h.Date, DateTimeKind.Utc).AddMinutes(p).ToLocalTime(); Por(a, Horas(dn)); Por(b, Horas(dp)); double k = (h - dn).TotalMinutes / (dp - dn).TotalMinutes; bool dia = k >= 0 && k <= 1; o.Visibility = dia ? Visibility.Visible : Visibility.Collapsed; if (dia) { double x = Math.PI * (1 - k); Canvas.SetLeft(o, 125 + 110 * Math.Cos(x) - 12); Canvas.SetTop(o, 86 - 72 * Math.Sin(x) - 12); } TimeSpan f = dia ? dp - h : (k > 1 ? dn.AddDays(1) : dn) - h; Por(d, (dia ? "O sol se põe em " : "O sol nasce em ") + (f.TotalHours >= 1 ? (int)f.TotalHours + " h " : "") + f.Minutes + " min");
            }; return s;
        }

        // ---------- Computador ----------
        FrameworkElement AtalhosFixados()
        {
            WrapPanel w = new WrapPanel(); w.MaxWidth = 292; int n = 0; foreach (Fixado z in Tema.C.Fixados) { if (z.Separador || n >= 16) continue; n++; Fixado f = z; Botao b = new Botao(Centro(Icones.App(f.Nome, f.Id, f.Arquivo, f.Icone, 38)), f.Nome, delegate { Apps.Abrir(f.Id, f.Arquivo); }); b.Width = b.Height = 66; b.CornerRadius = new CornerRadius(18); b.Margin = new Thickness(3); b.Tom(tinta); w.Children.Add(b); }
            if (n > 0) return w; TextBlock t = Ui.Texto("Fixe programas na barra e eles aparecem aqui.", 15, fraca, false); t.MaxWidth = 230; return t;
        }
        FrameworkElement Pilha1()
        {
            StackPanel s = Lado(); Grid g = new Grid(); g.Width = g.Height = 92; Anel a = new Anel(9, alto, ac); g.Children.Add(a); TextBlock t = Centro(Txt(21, tinta, true)); g.Children.Add(t); s.Children.Add(g); StackPanel q = Pilha(0); q.VerticalAlignment = VerticalAlignment.Center; q.Margin = new Thickness(16, 0, 0, 0); TextBlock n = Txt(17, tinta, true), d = Txt(14, fraca, false); n.Text = "Bateria"; q.Children.Add(n); q.Children.Add(d); s.Children.Add(q); cada = 30;
            passar = delegate { SYSTEM_POWER_STATUS p; if (!Nat.GetSystemPowerStatus(out p) || p.BatteryLifePercent > 100 || (p.BatteryFlag & 128) != 0) { Por(t, "--"); Por(d, "Este PC não tem bateria"); return; } Por(t, p.BatteryLifePercent + "%"); a.SetValue(Anel.ValorProperty, p.BatteryLifePercent / 100.0); int f = p.BatteryLifeTime; Por(d, p.ACLineStatus == 1 ? "Na tomada" : f > 0 ? "Restam " + f / 3600 + " h " + f / 60 % 60 + " min" : "Usando a bateria"); }; return s;
        }

        // ---------- Dia a dia ----------
        static string Hoje { get { return DateTime.Today.ToString("yyyyMMdd"); } }
        FrameworkElement Agua()
        {
            StackPanel s = Pilha(240); TextBlock a = Txt(17, tinta, true), b = Txt(14, fraca, false); b.VerticalAlignment = VerticalAlignment.Center; a.Text = "Água"; s.Children.Add(Pontas(a, b)); WrapPanel w = new WrapPanel(); w.Margin = new Thickness(-3, 10, -3, 0); s.Children.Add(w); Action pinta = null; pinta = delegate
            {
                if (C.Marcas != Hoje) { C.Marcas = Hoje; C.Conta = 0; } w.Children.Clear(); int m = C.Meta; for (int i = 0; i < m; i++) { int k = i + 1; bool cheio = i < C.Conta; Path p = new Path(); p.Data = Geometry.Parse("M2,2 L20,2 L17.5,26 Q17.2,28 15,28 L7,28 Q4.8,28 4.5,26 Z"); p.Stroke = Tema.B(cheio ? ac : fraca); p.StrokeThickness = 2; p.StrokeLineJoin = PenLineJoin.Round; p.Fill = cheio ? Tema.B(ac) : Brushes.Transparent; p.Width = 22; p.Height = 30; Botao x = new Botao(Centro(p), null, delegate { C.Conta = C.Conta == k ? k - 1 : k; Tema.C.Salvar(); pinta(); }); x.Width = 40; x.Height = 44; x.CornerRadius = new CornerRadius(12); x.Margin = new Thickness(0, 0, 1, 2); w.Children.Add(x); }
                Por(b, C.Conta >= m ? "meta do dia cumprida" : C.Conta + " de " + m + " copos");
            }; pinta(); cada = 60; passar = delegate { if (C.Marcas != Hoje) pinta(); }; return s;
        }
        public static int Seguidos(HashSet<string> m, DateTime hoje) { int n = 0; DateTime d = m.Contains(hoje.ToString("yyyyMMdd")) ? hoje : hoje.AddDays(-1); while (m.Contains(d.ToString("yyyyMMdd"))) { n++; d = d.AddDays(-1); } return n; }
        FrameworkElement Habito()
        {
            StackPanel s = Pilha(286); TextBlock a = Txt(17, tinta, true), b = Txt(14, fraca, false); a.Text = string.IsNullOrEmpty(C.Texto) ? "Meu hábito" : C.Texto; b.VerticalAlignment = VerticalAlignment.Center; s.Children.Add(Pontas(a, b)); StackPanel l = Lado(); l.Margin = new Thickness(0, 12, 0, 0); s.Children.Add(l); string visto = null; Action pinta = null; pinta = delegate
            {
                visto = Hoje; HashSet<string> m = new HashSet<string>((C.Marcas ?? "").Split(',')); m.Remove(""); l.Children.Clear(); for (int i = 6; i >= 0; i--) { DateTime d = DateTime.Today.AddDays(-i); string k = d.ToString("yyyyMMdd"); bool ok = m.Contains(k); StackPanel q = Pilha(0); TextBlock t = Txt(12.5, i == 0 ? ac : fraca, i == 0); t.Text = d.ToString("ddd", PT).TrimEnd('.'); t.HorizontalAlignment = HorizontalAlignment.Center; Border o = new Border(); o.Width = o.Height = 28; o.CornerRadius = new CornerRadius(10); o.Margin = new Thickness(0, 6, 0, 0); o.Background = Tema.B(ok ? ac : alto); if (ok) o.Child = Topo.Tr("certo", 16, C.Destaque && !C.SemFundo ? Tema.Ac : Tema.On); q.Children.Add(t); q.Children.Add(o); Botao x = new Botao(Centro(q), null, delegate { if (!m.Remove(k)) m.Add(k); List<string> r = new List<string>(m); r.Sort(); if (r.Count > 400) r.RemoveRange(0, r.Count - 400); C.Marcas = string.Join(",", r.ToArray()); Tema.C.Salvar(); pinta(); }); x.Width = 40; x.Height = 60; x.CornerRadius = new CornerRadius(12); x.Margin = new Thickness(0, 0, 1, 0); l.Children.Add(x); }
                int n = Seguidos(m, DateTime.Today); Por(b, n == 0 ? "comece hoje" : n == 1 ? "1 dia" : n + " dias seguidos");
            }; pinta(); cada = 60; passar = delegate { if (visto != Hoje) pinta(); }; return s;
        }
        FrameworkElement TextoLivre() { TextBlock t = Ui.Texto(string.IsNullOrEmpty(C.Texto) ? "Escreva em Widgets, nas configurações." : C.Texto, 30, ac, true); t.MaxWidth = 520; t.TextAlignment = TextAlignment.Center; return t; }
        // Escritas para a barra, uma por dia
        static readonly string[] FRASES = { "Comece pequeno, mas comece hoje.", "Um passo por dia também chega longe.", "Descansar faz parte do trabalho.", "O simples bem feito já é muito.", "Hoje é um bom dia para terminar algo.", "Errar rápido é aprender cedo.", "Cuide de uma coisa de cada vez.", "Quem anota não precisa carregar na cabeça.", "Beba água e respire fundo.", "O melhor momento para arrumar é agora.", "Feito com calma, sai melhor.", "Menos abas, mais foco.", "Você já resolveu coisas mais difíceis.", "A pressa esconde os detalhes.", "Todo projeto grande foi uma ideia pequena.", "Pergunte: isso precisa mesmo existir?", "Uma pausa curta vale uma hora de cansaço.", "Guarde energia para o que importa.", "Amanhã agradece o que você adianta hoje.", "Não precisa ser perfeito para ser útil.", "Mude o ângulo antes de desistir.", "Comemore também as vitórias pequenas.", "Ideia sem teste é só palpite.", "O hábito vence a vontade.", "Faça uma coisa gentil hoje.", "Silêncio também é ferramenta.", "Quem termina aprende duas vezes.", "Dê nome ao problema e ele diminui.", "Uma lista curta é uma lista possível.", "Olhe pela janela por um minuto.", "Curiosidade abre mais portas que certeza." };
        FrameworkElement FraseDoDia() { StackPanel s = Pilha(300); TextBlock t = Ui.Texto("", 22, tinta, true); t.LineHeight = 29; Border r = new Border(); r.Width = 34; r.Height = 4; r.CornerRadius = new CornerRadius(2); r.Background = Tema.B(ac); r.HorizontalAlignment = HorizontalAlignment.Left; r.Margin = new Thickness(0, 0, 0, 12); s.Children.Add(r); s.Children.Add(t); cada = 60; passar = delegate { Por(t, FRASES[(DateTime.Today.Year * 7 + DateTime.Today.DayOfYear) % FRASES.Length]); }; return s; }
        FrameworkElement Dado1()
        {
            StackPanel s = Pilha(200); TextBlock t = Txt(64, ac, true), d = Txt(14, fraca, false); t.Text = "?"; d.Text = "Escolha um"; t.HorizontalAlignment = d.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(t); s.Children.Add(d); StackPanel l = Lado(); l.HorizontalAlignment = HorizontalAlignment.Center; l.Margin = new Thickness(0, 10, 0, 0); s.Children.Add(l); DispatcherTimer gira = new DispatcherTimer(); gira.Interval = TimeSpan.FromMilliseconds(60); int resta = 0, lados = 6; Action joga = delegate { int n = sorte.Next(1, lados + 1); t.Text = lados == 2 ? n == 1 ? "Cara" : "Coroa" : n.ToString(); }; gira.Tick += delegate { joga(); if (--resta <= 0) { gira.Stop(); d.Text = lados == 2 ? "Moeda" : "Dado de " + lados + " lados"; } }; limpa = delegate { gira.Stop(); };
            foreach (int z in new[] { 2, 6, 20 }) { int k = z; TextBlock n = Centro(Txt(14, tinta, false)); n.Text = z == 2 ? "Moeda" : "D" + z; Botao b = new Botao(n, null, delegate { lados = k; t.FontSize = k == 2 ? 44 : 64; resta = Tema.C.Animar ? 9 : 1; d.Text = " "; gira.Stop(); gira.Start(); }); b.Width = z == 2 ? 66 : 50; b.Height = 36; b.Tom(tinta); b.Fundo(alto); b.Margin = new Thickness(3, 0, 3, 0); l.Children.Add(b); } return s;
        }
    }
}
