// Widgets que chegaram na 11.5: mascote, disco de musica, tarefas, noticias, internet, discos, relogio mundial, progresso, saudacao e lua.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace BarraLateral
{
    public partial class Widget
    {
        Action limpa; // desliga o que o conteudo atual deixou rodando
        static StackPanel Pilha(double largura) { StackPanel s = new StackPanel(); if (largura > 0) s.Width = largura; return s; }
        static TextBlock Por(Panel p, TextBlock t, double acima) { t.Margin = new Thickness(0, acima, 0, 0); p.Children.Add(t); return t; }
        // Barrinha de progresso. O valor vai de 0 a 1
        Border Trilho(double largura, out Action<double> valor)
        {
            Border f = new Border(), c = new Border(); f.Width = largura; f.Height = c.Height = 8; f.CornerRadius = c.CornerRadius = new CornerRadius(4); f.Background = Tema.B(alto); c.Background = Tema.B(ac); c.HorizontalAlignment = HorizontalAlignment.Left; c.Width = 0; f.Child = c; valor = delegate(double v) { c.Width = double.IsNaN(v) || v <= 0 ? 0 : Math.Max(8, largura * Math.Min(1, v)); }; return f;
        }
        static DockPanel Pontas(TextBlock a, TextBlock b) { DockPanel d = new DockPanel(); DockPanel.SetDock(b, Dock.Right); b.Margin = new Thickness(10, 0, 0, 0); d.Children.Add(b); d.Children.Add(a); return d; }

        // ---------- Danca: so se mexe com musica tocando e a area de trabalho a vista ----------
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
        void Dancarino(List<IDanca> quem, Action<Musica> mudou)
        {
            DispatcherTimer t = new DispatcherTimer(DispatcherPriority.Render); t.Interval = TimeSpan.FromMilliseconds(45); System.Diagnostics.Stopwatch r = System.Diagnostics.Stopwatch.StartNew(); Medida som = new Medida(); double vivo = 0; int n = 0; bool coberto = false, limpo = false; Action para = delegate { t.Stop(); som.Fechar(); foreach (IDanca d in quem) d.Quadro(0, 0, false); };
            t.Tick += delegate { if (n++ % 20 == 0) { IntPtr f = Nat.GetForegroundWindow(); coberto = !IsVisible || f != IntPtr.Zero && IsZoomed(f); } if (coberto) return; vivo += (som.Ler() - vivo) * .45; foreach (IDanca d in quem) d.Quadro(r.Elapsed.TotalSeconds, vivo, true); };
            Action<Musica> chegou = delegate(Musica m) { if (limpo || fim) return; if (mudou != null) mudou(m); if (m.Tem && m.Tocando) { if (!t.IsEnabled) t.Start(); } else if (t.IsEnabled) para(); };
            limpa = delegate { limpo = true; if (t.IsEnabled) para(); }; chegou(Midia.Agora); Midia.Ouvir(this, delegate(Musica m) { Dispatcher.BeginInvoke(new Action(delegate { chegou(m); })); }, true);
        }
        FrameworkElement Bicho() { FrameworkElement f = Mascotes.Novo(string.IsNullOrEmpty(C.Texto) ? Tema.C.Mascote : C.Texto); f.Width = 200; f.Height = 184; Dancarino(new List<IDanca> { (IDanca)f }, null); return f; }
        FrameworkElement Vitrola()
        {
            StackPanel s = Pilha(240); Grid g = new Grid(); g.Width = g.Height = 220; AnelSom a = new AnelSom(); g.Children.Add(a); Border capa, cb = Topo.Capa(146, 73, out capa); cb.HorizontalAlignment = HorizontalAlignment.Center; cb.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(cb); s.Children.Add(g);
            TextBlock t = Por(s, Txt(17, tinta, true), 6), q = Por(s, Txt(14, fraca, false), 0); t.HorizontalAlignment = q.HorizontalAlignment = HorizontalAlignment.Center; Dancarino(new List<IDanca> { a }, delegate(Musica m) { Por(t, m.Tem ? m.Titulo : "Nada tocando"); Por(q, m.Tem ? (m.Artista == "" ? m.Fonte : m.Artista) : "Só músicas aparecem aqui"); Topo.PorCapa(capa, m.Capa); }); return s;
        }

        // ---------- Tarefas: uma por linha, com "x " na frente das prontas ----------
        FrameworkElement Tarefas()
        {
            StackPanel s = Pilha(270); TextBlock cab = Txt(17, tinta, true), falta = Txt(14, fraca, false); falta.VerticalAlignment = VerticalAlignment.Center; s.Children.Add(Pontas(cab, falta)); cab.Text = "Tarefas"; StackPanel l = Pilha(0); l.Margin = new Thickness(0, 8, 0, 8); s.Children.Add(l); List<string> ts = new List<string>(); foreach (string x in (C.Texto ?? "").Split('\n')) if (x.Trim().Length > 2) ts.Add(x.TrimEnd('\r')); Action pinta = null, salva = delegate { C.Texto = string.Join("\n", ts.ToArray()); Tema.C.Salvar(); pinta(); };
            pinta = delegate
            {
                l.Children.Clear(); int f = 0; for (int i = 0; i < ts.Count && i < 12; i++)
                {
                    int k = i; bool ok = ts[i].StartsWith("x "); if (!ok) f++; Border q = new Border(); q.Width = q.Height = 20; q.CornerRadius = new CornerRadius(7); q.BorderThickness = new Thickness(2); q.BorderBrush = Tema.B(ok ? ac : fraca); q.Background = ok ? Tema.B(ac) : Brushes.Transparent; if (ok) q.Child = Topo.Tr("certo", 13, C.Destaque && !C.SemFundo ? Tema.Ac : Tema.On);
                    TextBlock t = Txt(15, ok ? fraca : tinta, false); t.Text = ts[i].Substring(2); t.Margin = new Thickness(10, 0, 4, 0); t.VerticalAlignment = VerticalAlignment.Center; if (ok) t.TextDecorations = TextDecorations.Strikethrough; DockPanel d = new DockPanel(); d.Children.Add(q); d.Children.Add(t); Botao b = new Botao(d, null, delegate { if (k < ts.Count) { ts[k] = (ts[k].StartsWith("x ") ? "- " : "x ") + ts[k].Substring(2); salva(); } }); b.Height = 32; b.Padding = new Thickness(6, 0, 4, 0); b.CornerRadius = new CornerRadius(10); b.Margin = new Thickness(-6, 0, -6, 0); b.Tom(tinta);
                    Botao x = new Botao(Icones.Traco("x", 12), null, delegate { if (k < ts.Count) { ts.RemoveAt(k); salva(); } }); x.Width = x.Height = 24; x.CornerRadius = new CornerRadius(12); x.Tom(fraca); DockPanel lin = new DockPanel(); DockPanel.SetDock(x, Dock.Right); x.Margin = new Thickness(6, 0, -4, 0); lin.Children.Add(x); lin.Children.Add(b); l.Children.Add(lin);
                }
                falta.Text = ts.Count == 0 ? "" : f == 0 ? "tudo pronto" : f == 1 ? "falta 1" : "faltam " + f;
            };
            Grid e = new Grid(); TextBox n = new TextBox(); n.Background = Brushes.Transparent; n.BorderThickness = new Thickness(0); n.Foreground = Tema.B(tinta); n.CaretBrush = Tema.B(ac); n.SelectionBrush = Tema.B(ac); n.FontFamily = Tema.Fonte; n.FontSize = 15; n.MaxLength = 120; n.Cursor = Cursors.IBeam; n.ContextMenu = null; n.VerticalContentAlignment = VerticalAlignment.Center; TextBlock dica = Txt(15, fraca, false); dica.Text = "Nova tarefa e Enter"; dica.IsHitTestVisible = false; dica.VerticalAlignment = VerticalAlignment.Center; dica.Margin = new Thickness(3, 0, 0, 0); n.TextChanged += delegate { dica.Visibility = n.Text == "" ? Visibility.Visible : Visibility.Hidden; };
            n.PreviewMouseLeftButtonDown += delegate { Activate(); }; n.KeyDown += delegate(object o, KeyEventArgs k) { if (k.Key != Key.Enter) return; k.Handled = true; string v = n.Text.Trim(); if (v == "") return; if (ts.Count >= 12) { int feita = ts.FindIndex(delegate(string y) { return y.StartsWith("x "); }); if (feita < 0) return; ts.RemoveAt(feita); } ts.Add("- " + v); n.Text = ""; salva(); };
            Border cx = new Border(); cx.CornerRadius = new CornerRadius(12); cx.Background = Tema.B(alto); cx.Height = 38; cx.Padding = new Thickness(10, 0, 10, 0); e.Children.Add(n); e.Children.Add(dica); cx.Child = e; s.Children.Add(cx); pinta(); return s;
        }

        // ---------- Noticias ----------
        FrameworkElement Manchetes()
        {
            StackPanel s = Pilha(330); DateTime pediu = DateTime.MinValue; Action pinta = delegate
            {
                s.Children.Clear(); List<Noticia> l = Noticias.Lista; TextBlock c = Txt(17, tinta, true); c.Text = "Notícias"; s.Children.Add(c); if (l == null || l.Count == 0) { s.Children.Add(Ui.Texto(Noticias.Erro ?? "Buscando as notícias...", 15, fraca, false)); return; }
                for (int i = 0; i < 4 && i < l.Count; i++) { string link = l[i].Link ?? ""; StackPanel q = Pilha(0); TextBlock t = Ui.Texto(l[i].Titulo, 15, tinta, false), f = Txt(13, fraca, false); t.MaxHeight = 42; t.TextTrimming = TextTrimming.CharacterEllipsis; string ha = Noticias.Ha(l[i].Quando); f.Text = l[i].Fonte + (ha == "" ? "" : "  ·  " + ha); q.Children.Add(t); q.Children.Add(f); Botao b = new Botao(q, null, delegate { if (link.StartsWith("https://") || link.StartsWith("http://")) Apps.Uri(link); }); b.Tom(tinta); b.CornerRadius = new CornerRadius(12); b.Padding = new Thickness(10, 7, 10, 7); b.Margin = new Thickness(-10, i == 0 ? 6 : 0, -10, 0); s.Children.Add(b); }
            };
            pinta(); cada = 60; passar = delegate { if ((DateTime.Now - pediu).TotalMinutes < (Noticias.Lista == null ? 1 : 20)) return; pediu = DateTime.Now; Noticias.Atualizar(delegate { Dispatcher.BeginInvoke(new Action(delegate { if (!fim && C.Tipo == "noticias") pinta(); })); }); }; return s;
        }

        // ---------- Internet e discos ----------
        FrameworkElement Internet()
        {
            StackPanel s = Pilha(250); TextBlock a = Txt(14, fraca, false), b = Txt(14, fraca, false), d = Txt(24, tinta, true), u = Txt(24, tinta, true); a.Text = "Baixando"; b.Text = "Enviando"; Grid g = new Grid(); g.ColumnDefinitions.Add(new ColumnDefinition()); g.ColumnDefinitions.Add(new ColumnDefinition()); StackPanel e = Pilha(0), f = Pilha(0); e.Children.Add(a); e.Children.Add(d); f.Children.Add(b); f.Children.Add(u); Grid.SetColumn(f, 1); g.Children.Add(e); g.Children.Add(f); s.Children.Add(g);
            Canvas c = new Canvas(); c.Height = 54; c.Width = 250; c.Margin = new Thickness(0, 12, 0, 0); c.ClipToBounds = true; Polygon area = new Polygon(); Color fr = ac; fr.A = 50; area.Fill = Tema.B(fr); Polyline li = new Polyline(); li.Stroke = Tema.B(ac); li.StrokeThickness = 2.4; li.StrokeLineJoin = PenLineJoin.Round; c.Children.Add(area); c.Children.Add(li); s.Children.Add(c); List<double> h = new List<double>(); cada = 2;
            passar = delegate { Por(d, Maquina.Taxa(Widgets.Pc.Desce)); Por(u, Maquina.Taxa(Widgets.Pc.Sobe)); h.Add(Widgets.Pc.Desce); if (h.Count > 40) h.RemoveAt(0); double m = 65536; foreach (double v in h) m = Math.Max(m, v); PointCollection p = new PointCollection(), q = new PointCollection(); for (int i = 0; i < h.Count; i++) { Point k = new Point(250 - (h.Count - 1 - i) * 250.0 / 39, 52 - 48 * h[i] / m); p.Add(k); q.Add(k); } if (p.Count > 0) { q.Add(new Point(250, 56)); q.Add(new Point(p[0].X, 56)); } li.Points = p; area.Points = q; }; return s;
        }
        static string Espaco(double gb) { return gb >= 1000 ? (gb / 1024).ToString("0.0") + " TB" : gb.ToString("0") + " GB"; }
        FrameworkElement Unidades()
        {
            StackPanel s = Pilha(260); string antes = null; bool lendo = false; cada = 60; Action<List<string[]>> pinta = delegate(List<string[]> l)
            {
                s.Children.Clear(); foreach (string[] x in l) { string raiz = x[0]; StackPanel q = Pilha(0); TextBlock n = Txt(15, tinta, true), f = Txt(14, fraca, false); n.Text = x[1]; f.Text = x[2]; f.VerticalAlignment = VerticalAlignment.Center; q.Children.Add(Pontas(n, f)); Action<double> v; Border t = Trilho(260, out v); t.Margin = new Thickness(0, 6, 0, 0); v(double.Parse(x[3], System.Globalization.CultureInfo.InvariantCulture)); q.Children.Add(t); Botao b = new Botao(q, null, delegate { Apps.Uri(raiz); }); b.Tom(tinta); b.CornerRadius = new CornerRadius(12); b.Padding = new Thickness(8, 6, 8, 8); b.Margin = new Thickness(-8, -2, -8, 4); s.Children.Add(b); } if (l.Count == 0) s.Children.Add(Ui.Texto("Nenhum disco encontrado.", 15, fraca, false));
            };
            // um disco dormindo pode demorar para responder: le fora da tela
            passar = delegate { if (lendo) return; lendo = true; System.Threading.ThreadPool.QueueUserWorkItem(delegate { List<string[]> l = new List<string[]>(); try { foreach (DriveInfo d in DriveInfo.GetDrives()) try { if (d.DriveType != DriveType.Fixed || !d.IsReady || l.Count >= 6) continue; double t = d.TotalSize / 1073741824.0, v = d.AvailableFreeSpace / 1073741824.0; if (t < 1) continue; l.Add(new[] { d.Name, (string.IsNullOrEmpty(d.VolumeLabel) ? "Disco" : d.VolumeLabel) + " (" + d.Name.TrimEnd('\\') + ")", Espaco(v) + " livres", (1 - v / t).ToString(System.Globalization.CultureInfo.InvariantCulture) }); } catch (Exception) { } } catch (Exception) { } string k = ""; foreach (string[] x in l) k += x[1] + x[2]; Dispatcher.BeginInvoke(new Action(delegate { lendo = false; if (fim || k == antes) return; antes = k; pinta(l); })); }); }; return s;
        }

        // ---------- Relogio mundial ----------
        public static readonly string[][] Cidades = { new[] { "Nova York", "Eastern Standard Time" }, new[] { "Los Angeles", "Pacific Standard Time" }, new[] { "Lisboa", "GMT Standard Time" }, new[] { "Londres", "GMT Standard Time" }, new[] { "Paris", "Romance Standard Time" }, new[] { "Berlim", "W. Europe Standard Time" }, new[] { "Moscou", "Russian Standard Time" }, new[] { "Dubai", "Arabian Standard Time" }, new[] { "Nova Déli", "India Standard Time" }, new[] { "Pequim", "China Standard Time" }, new[] { "Seul", "Korea Standard Time" }, new[] { "Tóquio", "Tokyo Standard Time" }, new[] { "Sydney", "AUS Eastern Standard Time" }, new[] { "Buenos Aires", "Argentina Standard Time" }, new[] { "Manaus", "SA Western Standard Time" }, new[] { "Brasília", "E. South America Standard Time" } };
        public static List<string> Escolhidas(WidgetConf c) { List<string> l = new List<string>(); foreach (string s in (string.IsNullOrEmpty(c.Texto) ? "Nova York,Lisboa,Tóquio" : c.Texto).Split(',')) if (Array.Exists(Cidades, delegate(string[] x) { return x[0] == s; })) l.Add(s); return l; }
        FrameworkElement Mundo()
        {
            StackPanel s = Pilha(250); List<Action> as_ = new List<Action>(); foreach (string nome in Escolhidas(C))
            {
                TimeZoneInfo z; try { z = TimeZoneInfo.FindSystemTimeZoneById(Array.Find(Cidades, delegate(string[] x) { return x[0] == nome; })[1]); } catch (Exception) { continue; } TextBlock n = Txt(16, tinta, true), d = Txt(13, fraca, false), h = Txt(26, ac, true); n.Text = nome; h.VerticalAlignment = VerticalAlignment.Center; StackPanel q = Pilha(0); q.Children.Add(n); q.Children.Add(d); DockPanel p = new DockPanel(); DockPanel.SetDock(h, Dock.Right); p.Children.Add(h); p.Children.Add(q); p.Margin = new Thickness(0, s.Children.Count == 0 ? 0 : 12, 0, 0); s.Children.Add(p);
                as_.Add(delegate { DateTime u = DateTime.UtcNow, t = TimeZoneInfo.ConvertTimeFromUtc(u, z), a = u.ToLocalTime(); int dias = (t.Date - a.Date).Days; double dif = Math.Round((t - a).TotalHours * 2) / 2; Por(h, t.ToString(Tema.C.Relogio12 ? "h:mm" : "HH:mm")); Por(d, (dias == 0 ? "Hoje" : dias > 0 ? "Amanhã" : "Ontem") + (dif == 0 ? ", mesma hora" : ", " + (dif > 0 ? "+" : "-") + Math.Abs(dif).ToString("0.#", PT) + " h")); });
            }
            if (as_.Count == 0) s.Children.Add(Ui.Texto("Escolha as cidades em Widgets, nas configurações.", 15, fraca, false)); cada = 60; passar = delegate { foreach (Action a in as_) a(); }; return s;
        }

        // ---------- Quanto ja passou do dia, da semana, do mes e do ano ----------
        public static double[] Passou(DateTime n) { DateTime d = n.Date, m = new DateTime(n.Year, n.Month, 1), a = new DateTime(n.Year, 1, 1), s = d.AddDays(-(((int)d.DayOfWeek + 6) % 7)); return new[] { (n - d).TotalDays, (n - s).TotalDays / 7, (n - m).TotalDays / (m.AddMonths(1) - m).TotalDays, (n - a).TotalDays / (a.AddYears(1) - a).TotalDays }; }
        FrameworkElement Progresso()
        {
            StackPanel s = Pilha(250); string[] ns = { "Dia", "Semana", "Mês", "Ano" }; TextBlock[] t = new TextBlock[4]; Action<double>[] v = new Action<double>[4]; for (int i = 0; i < 4; i++) { TextBlock n = Txt(15, tinta, true); n.Text = ns[i]; t[i] = Txt(14, fraca, false); t[i].VerticalAlignment = VerticalAlignment.Center; DockPanel d = Pontas(n, t[i]); d.Margin = new Thickness(0, i == 0 ? 0 : 12, 0, 6); s.Children.Add(d); s.Children.Add(Trilho(250, out v[i])); }
            cada = 60; passar = delegate { double[] p = Passou(DateTime.Now); for (int i = 0; i < 4; i++) { Por(t[i], (int)(p[i] * 100) + "%"); v[i](p[i]); } }; return s;
        }

        // ---------- Saudacao ----------
        FrameworkElement Ola()
        {
            StackPanel s = Pilha(0); s.MinWidth = 260; TextBlock a = Txt(32, ac, true), b = Txt(16, tinta, false), d = Txt(15, fraca, false); a.MaxWidth = b.MaxWidth = 460; s.Children.Add(a); Por(s, b, 4); Por(s, d, 2); cada = 60; passar = delegate { DateTime n = DateTime.Now; string q = string.IsNullOrEmpty(C.Texto) ? Environment.UserName : C.Texto; Por(a, (n.Hour < 5 ? "Boa madrugada" : n.Hour < 12 ? "Bom dia" : n.Hour < 18 ? "Boa tarde" : "Boa noite") + ", " + q); Por(b, Maiuscula(n.ToString("dddd, d 'de' MMMM", PT)) + ", " + n.ToString("HH:mm")); OmTudo c = Clima.Atual; Por(d, c == null || c.current == null ? "O PC está " + Maquina.Ligado() : Math.Round(c.current.temperature_2m) + "°, " + Clima.Nome(c.current.weather_code).ToLower(PT)); }; return s;
        }

        // ---------- Lua ----------
        // Idade da lua em ciclos, de 0 (nova) a 1. Parte da lua nova de 6 de janeiro de 2000, 18:14 UTC
        public static double Lua(DateTime utc) { double k = (utc - new DateTime(2000, 1, 6, 18, 14, 0, DateTimeKind.Utc)).TotalDays / 29.530588853; return k - Math.Floor(k); }
        public static string NomeDaLua(double f) { return f < .034 || f > .966 ? "Lua nova" : f < .216 ? "Lua crescente" : f < .284 ? "Quarto crescente" : f < .466 ? "Crescente gibosa" : f < .534 ? "Lua cheia" : f < .716 ? "Minguante gibosa" : f < .784 ? "Quarto minguante" : "Lua minguante"; }
        FrameworkElement FaseDaLua()
        {
            StackPanel s = Pilha(190); Grid g = new Grid(); g.Width = g.Height = 124; Ellipse e = new Ellipse(); e.Fill = Tema.B(alto); System.Windows.Shapes.Path luz = new System.Windows.Shapes.Path(); luz.Fill = Tema.B(Tema.Mix(ac, 35, Colors.White)); g.Children.Add(e); g.Children.Add(luz); s.Children.Add(g); TextBlock n = Por(s, Txt(17, tinta, true), 12), p = Por(s, Txt(14, fraca, false), 0); n.HorizontalAlignment = p.HorizontalAlignment = HorizontalAlignment.Center; cada = 60; DateTime feito = DateTime.MinValue;
            passar = delegate
            {
                if ((DateTime.Now - feito).TotalMinutes < 30) return; feito = DateTime.Now; double f = Lua(DateTime.UtcNow), c = Math.Cos(f * 2 * Math.PI), r = 62; bool cresce = f < .5; if (Clima.TemCidade && Tema.C.CidadeLat > 0) cresce = !cresce; // no hemisferio norte o lado aceso se inverte
                StreamGeometry q = new StreamGeometry(); using (StreamGeometryContext x = q.Open()) { x.BeginFigure(new Point(r, 0), true, true); x.ArcTo(new Point(r, 2 * r), new Size(r, r), 0, false, cresce ? SweepDirection.Counterclockwise : SweepDirection.Clockwise, true, false); x.ArcTo(new Point(r, 0), new Size(Math.Max(.01, Math.Abs(c) * r), r), 0, false, c > 0 == cresce ? SweepDirection.Clockwise : SweepDirection.Counterclockwise, true, false); } q.Freeze(); luz.Data = q; Por(n, NomeDaLua(f)); Por(p, Math.Round((1 - c) * 50) + "% iluminada");
            }; return s;
        }
    }
}
