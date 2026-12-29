// Tela de login da barra: cobre o PC, confere a senha com o proprio Windows (ou um PIN da barra) e sai.
// O que a mantem segura: teclas de atalho presas, um segundo processo que tranca o Windows se este cair,
// e o bloqueio verdadeiro do Windows sempre a um clique.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Security;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace BarraLateral
{
    [DataContract] public class LoginConf
    {
        [DataMember] public bool Ligada;        // os botoes de bloquear da barra abrem esta tela
        [DataMember] public bool AoLigar;       // tambem aparece logo depois de entrar no Windows
        [DataMember] public int Ociosa;         // minutos sem uso; 0: nunca
        [DataMember] public int Confere;        // 0 senha do Windows, 1 PIN da barra, 2 pelo proprio Windows, 3 sem senha
        [DataMember] public int Modelo;         // 0 painel lateral, 1 cartao, 2 tela toda desfocada
        [DataMember] public int Lado;           // 0 esquerda, 1 meio, 2 direita
        [DataMember] public int ImagemTipo;     // 0 papel de parede, 1 minha imagem, 2 cores do tema, 3 papel animado de outro programa
        [DataMember] public string Imagem;
        [DataMember] public string Saudacao;    // {nome} vira o nome mostrado
        [DataMember] public string Nome;        // vazio: o nome da conta
        [DataMember] public string Rodape;
        [DataMember] public bool Hora12, Segundos, Data, Mostrar, Energia, Foto, RelogioAntes;
        [DataMember] public int Campo;          // 0 contorno, 1 preenchido, 2 linha
        [DataMember] public int Cor;            // letras e contornos: 0 branco, 1 do tema, 2 minha cor
        [DataMember] public string CorMinha;
        [DataMember] public int Saida;          // 0 esmaece, 1 sobe
        [DataMember] public bool VivoCedo;      // ao ligar o PC, a area de trabalho carrega atras desta tela para a animacao comecar antes da senha
        [DataMember] public string BloqueioAntes; // imagem que o Windows usava no bloqueio dele, para devolver
        public LoginConf() { Padrao(); }
        [OnDeserializing] void Antes(StreamingContext c) { Padrao(); }
        void Padrao() { Ligada = Data = Mostrar = Energia = VivoCedo = true; Saudacao = "ようこそ"; Rodape = "Sessão: Celestia Bar"; CorMinha = "#ffffff"; }
        public string NomeVisto { get { return string.IsNullOrWhiteSpace(Nome) ? Environment.UserName : Nome.Trim(); } }
    }

    // ---------- Imagem de fundo, nitida e desfocada ----------
    public static class FundoLogin
    {
        static int[] cru; static string deQue; static int cw, ch; // so o tamanho pequeno, da previa, fica guardado
        public static void Esquecer() { cru = null; deQue = null; }
        static string Caminho() { LoginConf l = Tema.C.Login; return l.ImagemTipo == 2 ? null : l.ImagemTipo == 1 && !string.IsNullOrEmpty(l.Imagem) && File.Exists(l.Imagem) ? l.Imagem : l.ImagemTipo == 3 && PapelContinuo.Quadro != null ? PapelContinuo.Quadro : FundoTela.CaminhoAtual(); }

        static int[] Ler(string arq, int w, int h)
        {
            if (string.IsNullOrEmpty(arq) || !File.Exists(arq)) return null;
            try
            {
                using (FileStream f = new FileStream(arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    double iw, ih; BitmapFrame q = BitmapDecoder.Create(f, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0]; iw = q.PixelWidth; ih = q.PixelHeight; f.Position = 0;
                    double k = Math.Max(w / iw, h / ih); BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreColorProfile; if (k < .95) b.DecodePixelWidth = (int)Math.Ceiling(iw * k) + 1; b.StreamSource = f; b.EndInit();
                    BitmapSource s = b; double z = Math.Max((double)w / b.PixelWidth, (double)h / b.PixelHeight); if (z > 1.0001) { TransformedBitmap t = new TransformedBitmap(b, new ScaleTransform(z * 1.0005, z * 1.0005)); s = t; }
                    FormatConvertedBitmap c = new FormatConvertedBitmap(s, PixelFormats.Bgr32, null, 0); if (c.PixelWidth < w || c.PixelHeight < h) return null;
                    int[] p = new int[w * h]; c.CopyPixels(new Int32Rect((c.PixelWidth - w) / 2, (c.PixelHeight - h) / 2, w, h), p, w * 4, 0); return p;
                }
            }
            catch (Exception e) { Registro.Erro("imagem do login " + arq, e); return null; }
        }
        // Fundo escuro com dois brilhos na cor de destaque
        static int[] DoTema(int w, int h, Color fundo, Color ac)
        {
            int[] p = new int[w * h]; double r = fundo.R * .7, g = fundo.G * .7, b = fundo.B * .7;
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    double u = (double)x / h, v = (double)y / h, d1 = (u - 1.35) * (u - 1.35) + (v - .25) * (v - .25), d2 = (u - .35) * (u - .35) + (v - 1.05) * (v - 1.05), k = .62 * Math.Exp(-d1 * 3.2) + .4 * Math.Exp(-d2 * 4.5);
                    p[y * w + x] = (int)(r + (ac.R - r) * k) << 16 | (int)(g + (ac.G - g) * k) << 8 | (int)(b + (ac.B - b) * k);
                }
            return p;
        }
        static BitmapSource Virar(int[] p, int w, int h) { BitmapSource b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, p, w * 4); b.Freeze(); return b; }
        // Media corrida em linha; feita tres vezes em cada direcao fica igual a um desfoque de verdade
        static void Linha(int[] a, int[] z, int ini, int passo, int n, int r)
        {
            int sr = 0, sg = 0, sb = 0, t = r * 2 + 1; for (int i = -r; i <= r; i++) { int c = a[ini + Math.Max(0, Math.Min(n - 1, i)) * passo]; sr += c >> 16 & 255; sg += c >> 8 & 255; sb += c & 255; }
            for (int i = 0; i < n; i++)
            {
                z[ini + i * passo] = (sr / t) << 16 | (sg / t) << 8 | sb / t; int e = a[ini + Math.Min(n - 1, i + r + 1) * passo], s = a[ini + Math.Max(0, i - r) * passo];
                sr += (e >> 16 & 255) - (s >> 16 & 255); sg += (e >> 8 & 255) - (s >> 8 & 255); sb += (e & 255) - (s & 255);
            }
        }
        // Versao curta, para muitos quadros por segundo: le um ponto sim, um nao
        public static void Desfocar(int[] p, int w, int h, int f, double raio, int[] a, int[] z)
        {
            int bw = w / f, bh = h / f; for (int y = 0; y < bh; y++) for (int x = 0; x < bw; x++) { int r = 0, g = 0, b = 0, n = 0; for (int j = 0; j < f; j += 2) for (int i = 0; i < f; i += 2) { int c = p[(y * f + j) * w + x * f + i]; r += c >> 16 & 255; g += c >> 8 & 255; b += c & 255; n++; } a[y * bw + x] = (r / n) << 16 | (g / n) << 8 | b / n; }
            int k = (int)Math.Round(raio / f); if (k < 1) return; for (int v = 0; v < 3; v++) { for (int y = 0; y < bh; y++) Linha(a, z, y * bw, 1, bw, k); for (int x = 0; x < bw; x++) Linha(z, a, x, bw, bh, k); }
        }
        // Pode rodar em outro fio: as cores do tema chegam prontas
        public static void Preparar(int w, int h, bool guardar, Color fundo, Color ac, out BitmapSource nitida, out BitmapSource borrada)
        {
            string arq = Caminho(), que = null; if (guardar) { try { if (Tema.C.Login.ImagemTipo == 3) que = "vivo" + Environment.TickCount / 30000; else que = arq == null ? "tema" + fundo + ac : arq + File.GetLastWriteTimeUtc(arq).Ticks; } catch (Exception) { que = arq; } }
            int[] p; if (guardar && cru != null && deQue == que && cw == w && ch == h) p = cru; else { p = Tema.C.Login.ImagemTipo == 3 ? PapelVivo.Quadro(w, h) : null; if (p == null && arq != null) p = Ler(arq, w, h); if (p == null) p = DoTema(w, h, fundo, ac); if (guardar) { cru = p; deQue = que; cw = w; ch = h; } }
            int luz = (int)((100 - Aj.N("login.brilho")) * 2.56); if (luz < 256) { int[] q = guardar ? new int[p.Length] : p; for (int i = 0; i < p.Length; i++) { uint c = (uint)p[i]; q[i] = (int)(((c & 0xFF00FF) * (uint)luz >> 8 & 0xFF00FF) | ((c & 0xFF00) * (uint)luz >> 8 & 0xFF00)); } p = q; }
            nitida = Virar(p, w, h); double raio = Aj.N("login.borrao") * h / 1080; if (raio < 1) { borrada = nitida; return; }
            int f = Math.Max(1, Math.Min(8, (int)(raio / 3))), bw = Math.Max(1, w / f), bh = Math.Max(1, h / f); int[] a = new int[bw * bh], z = new int[bw * bh];
            for (int y = 0; y < bh; y++) for (int x = 0; x < bw; x++)
                {
                    int r = 0, g = 0, b = 0; for (int j = 0; j < f; j++) for (int i = 0; i < f; i++) { int c = p[(y * f + j) * w + x * f + i]; r += c >> 16 & 255; g += c >> 8 & 255; b += c & 255; } int n = f * f; a[y * bw + x] = (r / n) << 16 | (g / n) << 8 | b / n;
                }
            int k = Math.Max(1, (int)Math.Round(raio / f)); for (int v = 0; v < 3; v++) { for (int y = 0; y < bh; y++) Linha(a, z, y * bw, 1, bw, k); for (int x = 0; x < bw; x++) Linha(z, a, x, bw, bh, k); }
            borrada = Virar(a, bw, bh);
        }
    }

    // ---------- O que aparece na tela; a previa pequena e a tela de verdade usam a mesma ----------
    public class CenaLogin
    {
        public readonly Grid Raiz = new Grid(); public PasswordBox Senha; public TextBox Vista; public Action Entrar, PeloWindows; public Action<string> Energia;
        readonly TextBlock relogio, data, msg; readonly Border campoSenha, painel; readonly Image im; readonly StackPanel forma = new StackPanel(); readonly Botao botao; readonly TextBlock letreiro; readonly LoginConf l = Tema.C.Login; readonly Color cor; readonly TranslateTransform treme = new TranslateTransform(), sobe = new TranslateTransform(); bool aMostra = true, vendo;
        static Color A(Color c, int a) { return Color.FromArgb((byte)a, c.R, c.G, c.B); }

        TextBlock T(string s, double t, bool forte, int alfa) { TextBlock b = new TextBlock(); b.Text = s; b.FontSize = t; b.Foreground = Tema.B(A(cor, alfa)); if (forte) b.FontWeight = FontWeights.SemiBold; b.HorizontalAlignment = HorizontalAlignment.Center; b.TextAlignment = TextAlignment.Center; b.TextWrapping = TextWrapping.Wrap; return b; }
        Border Campo(UIElement x, double alt)
        {
            Border b = new Border(); b.Height = alt; b.Child = x; double r = Math.Min(alt / 2, Aj.N("login.raio"));
            if (l.Campo == 2) { b.BorderThickness = new Thickness(0, 0, 0, 1.5); b.BorderBrush = Tema.B(A(cor, 220)); b.Background = Brushes.Transparent; } else { b.CornerRadius = new CornerRadius(r); b.BorderThickness = new Thickness(l.Campo == 0 ? 1.5 : 0); b.BorderBrush = Tema.B(A(cor, 230)); b.Background = l.Campo == 1 ? Tema.B(A(cor, 40)) : Brushes.Transparent; } return b;
        }

        public CenaLogin(double w, double h, BitmapSource nitida, BitmapSource borrada, bool so, bool previa)
        {
            Color mc; cor = l.Cor == 1 ? Tema.Tinta : l.Cor == 2 && Aj.Cor(l.CorMinha, out mc) ? mc : Colors.White; Raiz.Width = w; Raiz.Height = h; Raiz.ClipToBounds = true; Raiz.Background = Brushes.Black; TextElement.SetFontFamily(Raiz, Tema.Fonte); TextOptions.SetTextFormattingMode(Raiz, TextFormattingMode.Ideal);
            im = new Image(); im.Source = nitida; im.Stretch = Stretch.Fill; im.Width = w; im.Height = h; RenderOptions.SetBitmapScalingMode(im, previa ? BitmapScalingMode.HighQuality : BitmapScalingMode.NearestNeighbor); Raiz.Children.Add(im); if (so) return;

            double lc = Aj.N("login.forma"), ca = Aj.N("login.campo"), vao = h * Aj.N("login.vao") / 1000; StackPanel tudo = new StackPanel(); tudo.Width = Math.Max(lc, Aj.N("login.relogio") * 5.4); tudo.HorizontalAlignment = HorizontalAlignment.Center; tudo.VerticalAlignment = VerticalAlignment.Center; TextElement.SetFontFamily(tudo, Tema.Fonte);
            if (l.Foto) tudo.Children.Add(Retrato()); if (!string.IsNullOrWhiteSpace(l.Saudacao)) { TextBlock sa = T(l.Saudacao.Replace("{nome}", l.NomeVisto), Aj.N("login.saudacao"), false, 255); sa.TextWrapping = TextWrapping.NoWrap; Viewbox vs = new Viewbox(); vs.StretchDirection = StretchDirection.DownOnly; vs.HorizontalAlignment = HorizontalAlignment.Center; vs.Child = sa; tudo.Children.Add(vs); } // comprida demais: encolhe em vez de quebrar
            relogio = T("", Aj.N("login.relogio"), false, 255); relogio.TextWrapping = TextWrapping.NoWrap; tudo.Children.Add(relogio); data = T("", 18, false, 235); data.Margin = new Thickness(0, 2, 0, 0); if (l.Data) tudo.Children.Add(data); Hora();

            forma.Width = lc; forma.Margin = new Thickness(0, vao, 0, 0); forma.RenderTransform = sobe; tudo.Children.Add(forma);
            Grid gu = new Grid(); FrameworkElement ic = Icones.Traco("pessoa", ca * .46); ic.HorizontalAlignment = HorizontalAlignment.Left; ic.Margin = new Thickness(l.Campo == 2 ? 2 : ca * .42, 0, 0, 0); TextElement.SetForeground(ic, Tema.B(cor)); gu.Children.Add(ic); TextBlock nu = T(l.NomeVisto, ca * .42, false, 255); nu.VerticalAlignment = VerticalAlignment.Center; nu.TextWrapping = TextWrapping.NoWrap; nu.TextTrimming = TextTrimming.CharacterEllipsis; nu.MaxWidth = lc - ca * 2.4; gu.Children.Add(nu); forma.Children.Add(Campo(gu, ca));
            bool pede = l.Confere < 2; if (pede)
            {
                Grid gs = new Grid(); TextBlock dica = T(l.Confere == 1 ? "PIN" : "Senha", ca * .42, false, 130); dica.VerticalAlignment = VerticalAlignment.Center; dica.IsHitTestVisible = false; gs.Children.Add(dica);
                Senha = new PasswordBox(); Vista = new TextBox(); Vista.Visibility = Visibility.Collapsed; Vista.TextAlignment = TextAlignment.Center; Senha.HorizontalContentAlignment = HorizontalAlignment.Center; Senha.SelectionBrush = Vista.SelectionBrush = Tema.B(Tema.Ac); Senha.CaretBrush = Vista.CaretBrush = Tema.B(cor); Senha.PasswordChar = '•'; Senha.MaxLength = Vista.MaxLength = 256; Vista.IsUndoEnabled = false; InputMethod.SetIsInputMethodEnabled(Vista, false);
                foreach (Control c in new Control[] { Senha, Vista }) { c.Background = Brushes.Transparent; c.BorderThickness = new Thickness(0); c.Foreground = Tema.B(cor); c.FontSize = c == Senha ? ca * .52 : ca * .42; c.VerticalContentAlignment = VerticalAlignment.Center; c.FocusVisualStyle = null; c.Margin = new Thickness(ca * .5, 0, ca * .5, 0); c.ContextMenu = null; gs.Children.Add(c); }
                RoutedEventHandler mudou = delegate { bool tem = (vendo ? Vista.Text.Length : Senha.SecurePassword.Length) > 0; dica.Visibility = tem ? Visibility.Hidden : Visibility.Visible; botao.Ativo = tem; if (tem) Dizer("", false); Revelar(); }; Senha.PasswordChanged += mudou; Vista.TextChanged += delegate { mudou(null, null); };
                campoSenha = Campo(gs, ca); campoSenha.Margin = new Thickness(0, 18, 0, 0); campoSenha.RenderTransform = treme; forma.Children.Add(campoSenha);
            }
            msg = T("", 13.5, false, 255); msg.TextWrapping = TextWrapping.Wrap; Grid lm = new Grid(); lm.Height = 36; lm.Margin = new Thickness(2, 6, 0, 0); if (pede && l.Mostrar) lm.Children.Add(Marcador()); msg.HorizontalAlignment = pede && l.Mostrar ? HorizontalAlignment.Right : HorizontalAlignment.Center; msg.TextAlignment = pede && l.Mostrar ? TextAlignment.Right : TextAlignment.Center; msg.VerticalAlignment = VerticalAlignment.Center; msg.MaxWidth = pede && l.Mostrar ? lc - 150 : lc; lm.Children.Add(msg); forma.Children.Add(lm);

            letreiro = new TextBlock(); letreiro.Text = "Entrar"; letreiro.FontSize = ca * .42; letreiro.HorizontalAlignment = HorizontalAlignment.Center; letreiro.VerticalAlignment = VerticalAlignment.Center; botao = new Botao(letreiro, null, delegate { if (Entrar != null) Entrar(); }); botao.Height = ca; botao.CornerRadius = new CornerRadius(l.Campo == 2 ? Math.Min(8, Aj.N("login.raio")) : Math.Min(ca / 2, Aj.N("login.raio"))); botao.Margin = new Thickness(0, vao * .55, 0, 0); botao.Fundo(A(cor, 62)); botao.Tom(A(cor, 210)); botao.Ativo = !pede; forma.Children.Add(botao);
            DockPanel pe = new DockPanel(); pe.Margin = new Thickness(2, 6, 0, 0); pe.MinHeight = 28; if (pede) { TextBlock pw = new TextBlock(); pw.Text = "Entrar pelo Windows"; pw.FontSize = 14; pw.VerticalAlignment = VerticalAlignment.Center; pw.Margin = new Thickness(8, 0, 8, 0); Botao bw = new Botao(pw, null, delegate { if (PeloWindows != null) PeloWindows(); }); bw.Height = 28; bw.CornerRadius = new CornerRadius(9); bw.Tom(A(cor, 235)); DockPanel.SetDock(bw, Dock.Right); pe.Children.Add(bw); }
            TextBlock ro = T(l.Rodape ?? "", 14, false, 235); ro.HorizontalAlignment = pede ? HorizontalAlignment.Left : HorizontalAlignment.Center; ro.VerticalAlignment = VerticalAlignment.Center; ro.TextWrapping = TextWrapping.NoWrap; ro.TextTrimming = TextTrimming.CharacterEllipsis; pe.Children.Add(ro); forma.Children.Add(pe);

            // o painel mostra o mesmo pedaco da imagem, desfocado
            double pw2 = w, ph = h, px = 0, py = 0; int lado = l.Lado; double ra = 0; FrameworkElement dentro = tudo;
            if (l.Modelo == 0) { pw2 = Math.Round(w * Aj.N("login.largura") / 100); px = lado == 0 ? 0 : lado == 1 ? Math.Round((w - pw2) / 2) : w - pw2; }
            else if (l.Modelo == 1) { tudo.Margin = new Thickness(46, 40, 46, 34); tudo.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); pw2 = Math.Ceiling(tudo.DesiredSize.Width); ph = Math.Min(h - 40, Math.Ceiling(tudo.DesiredSize.Height)); double bo = Math.Round(h * .06); px = lado == 0 ? bo : lado == 1 ? Math.Round((w - pw2) / 2) : w - pw2 - bo; py = Math.Round((h - ph) / 2); ra = Aj.N("login.cartao"); }
            onde = new Rect(px / w, py / h, pw2 / w, ph / h); painel = new Border(); painel.Width = pw2; painel.Height = ph; painel.HorizontalAlignment = HorizontalAlignment.Left; painel.VerticalAlignment = VerticalAlignment.Top; painel.Margin = new Thickness(px, py, 0, 0); painel.CornerRadius = new CornerRadius(ra); painel.Background = Vidro(borrada);
            Border sombra = new Border(); sombra.CornerRadius = new CornerRadius(ra); sombra.Background = Tema.B(A(l.Cor == 1 ? Tema.Fundo : Colors.Black, (int)(Aj.N("login.escuro") * 2.55))); if (l.Modelo == 1) { sombra.BorderThickness = new Thickness(1); sombra.BorderBrush = Tema.B(A(cor, 46)); } painel.Child = sombra; Raiz.Children.Add(painel);
            Grid area = new Grid(); area.Width = pw2; area.Height = ph; area.HorizontalAlignment = HorizontalAlignment.Left; area.VerticalAlignment = VerticalAlignment.Top; area.Margin = painel.Margin; if (l.Modelo == 2 && lado != 1) { area.Width = w * .42; area.Margin = new Thickness(lado == 0 ? 0 : w * .58, 0, 0, 0); } area.Children.Add(dentro); Raiz.Children.Add(area);
            if (l.Energia)
            {
                StackPanel en = new StackPanel(); en.Orientation = Orientation.Horizontal; en.VerticalAlignment = VerticalAlignment.Bottom; foreach (string[] z in new[] { new[] { "moon", "suspender" }, new[] { "redo", "reiniciar" }, new[] { "power", "desligar" } }) { string k = z[1]; Botao b = new Botao(Icones.Traco(z[0], 20), null, delegate { if (Energia != null) Energia(k); }); b.Width = b.Height = 42; b.CornerRadius = new CornerRadius(21); b.Margin = new Thickness(4, 0, 4, 0); b.Tom(A(cor, 230)); en.Children.Add(b); }
                if (l.Modelo == 0) { en.HorizontalAlignment = HorizontalAlignment.Center; en.Margin = new Thickness(0, 0, 0, h * .035); area.Children.Add(en); } else { en.HorizontalAlignment = lado == 2 ? HorizontalAlignment.Left : HorizontalAlignment.Right; en.Margin = new Thickness(h * .035); Raiz.Children.Add(en); }
            }
            if (l.RelogioAntes && !previa) { aMostra = false; forma.Opacity = 0; sobe.Y = 26; if (l.Modelo == 2) painel.Opacity = 0; }
        }
        readonly Rect onde;
        Brush Vidro(BitmapSource b) { ImageBrush br = new ImageBrush(b); br.Viewbox = onde; br.Stretch = Stretch.Fill; RenderOptions.SetBitmapScalingMode(br, BitmapScalingMode.Linear); br.Freeze(); return br; }
        // A imagem que chegou atrasada entra sem mexer no que ja foi digitado
        public void Imagem(BitmapSource nitida, BitmapSource borrada) { im.Source = nitida; if (painel != null) painel.Background = Vidro(borrada); }
        // Quadros que mudam sozinhos: a imagem e a mesma, so os pontos dela mudam
        public void AoVivo(BitmapSource nitida, BitmapSource borrada)
        {
            im.Stretch = Stretch.UniformToFill; im.Source = nitida; if (painel == null) return; bool sem = Aj.N("login.borrao") < 8; ImageBrush br = new ImageBrush(sem ? nitida : borrada); br.Viewbox = onde; br.Stretch = Stretch.Fill; RenderOptions.SetBitmapScalingMode(br, BitmapScalingMode.Linear); painel.Background = br;
        }
        FrameworkElement Marcador()
        {
            StackPanel f = new StackPanel(); f.Orientation = Orientation.Horizontal; f.Margin = new Thickness(4, 0, 8, 0); Border q = new Border(); q.Width = q.Height = 13; q.CornerRadius = new CornerRadius(3); q.BorderThickness = new Thickness(1.4); q.BorderBrush = Tema.B(A(cor, 235)); q.Background = Brushes.Transparent; q.VerticalAlignment = VerticalAlignment.Center; f.Children.Add(q);
            TextBlock t = new TextBlock(); t.Text = l.Confere == 1 ? "Mostrar PIN" : "Mostrar senha"; t.FontSize = 14; t.Margin = new Thickness(7, 0, 0, 0); t.VerticalAlignment = VerticalAlignment.Center; f.Children.Add(t);
            Botao b = new Botao(f, null, null); b.Height = 28; b.CornerRadius = new CornerRadius(9); b.HorizontalAlignment = HorizontalAlignment.Left; b.Tom(A(cor, 235));
            b.Clique = delegate
            {
                vendo = !vendo; q.Background = vendo ? Tema.B(Tema.Ac) : Brushes.Transparent; if (vendo) { Vista.Text = Senha.Password; Vista.CaretIndex = Vista.Text.Length; } else { Senha.Password = Vista.Text; Vista.Clear(); }
                Vista.Visibility = vendo ? Visibility.Visible : Visibility.Collapsed; Senha.Visibility = vendo ? Visibility.Collapsed : Visibility.Visible; Focar();
            };
            return b;
        }
        FrameworkElement Retrato()
        {
            Border av = new Border(); av.Width = av.Height = 104; av.CornerRadius = new CornerRadius(52); av.Margin = new Thickness(0, 0, 0, 18); av.HorizontalAlignment = HorizontalAlignment.Center; av.BorderThickness = new Thickness(2); av.BorderBrush = Tema.B(A(cor, 220)); BitmapSource f = Foto();
            if (f != null) { ImageBrush i = new ImageBrush(f); i.Stretch = Stretch.UniformToFill; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); av.Background = i; } else { av.Background = Tema.B(Tema.Ac); string n = l.NomeVisto; TextBlock t = Ui.Texto(n.Length > 0 ? n.Substring(0, 1).ToUpper() : "?", 46, Tema.On, true); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; av.Child = t; } return av;
        }
        static BitmapSource Foto()
        {
            try { using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\AccountPicture\Users\" + WindowsIdentity.GetCurrent().User.Value)) { if (k == null) return null; foreach (string n in new[] { "Image240", "Image208", "Image192", "Image448", "Image96" }) { string a = k.GetValue(n) as string; if (a == null || !File.Exists(a)) continue; BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.DecodePixelWidth = 240; b.UriSource = new Uri(a); b.EndInit(); b.Freeze(); return b; } } }
            catch (Exception) { } return null;
        }

        public void Hora() { if (relogio == null) return; DateTime n = DateTime.Now; string s = n.ToString(l.Hora12 ? (l.Segundos ? "hh:mm:ss" : "hh:mm") : l.Segundos ? "HH:mm:ss" : "HH:mm"); if (l.Hora12) s += n.Hour < 12 ? " AM" : " PM"; if (relogio.Text != s) relogio.Text = s; string d = n.ToString("dddd, d 'de' MMMM 'de' yyyy", new System.Globalization.CultureInfo("pt-BR")); d = char.ToUpper(d[0]) + d.Substring(1); if (data.Text != d) data.Text = d; }
        public void Dizer(string t, bool erro) { if (msg == null) return; msg.Text = t; msg.Foreground = Tema.B(erro ? Color.FromRgb(255, 150, 160) : A(cor, 235)); }
        public string Dito { get { return msg == null ? "" : msg.Text; } }
        public void Focar() { if (Senha == null) return; if (vendo) Vista.Focus(); else Senha.Focus(); }
        public void Revelar() { if (aMostra) return; aMostra = true; Anim.Para(forma, UIElement.OpacityProperty, 1, .5, true, null); Anim.Para(sobe, TranslateTransform.YProperty, 0, .6, false, null); if (painel.Opacity < 1) Anim.Para(painel, UIElement.OpacityProperty, 1, .4, true, null); }
        public bool Escondida { get { return !aMostra; } }
        public void Ocupada(bool sim) { letreiro.Text = sim ? "Conferindo..." : "Entrar"; botao.IsHitTestVisible = !sim; if (!sim) Focar(); }
        public void Entrando() { Ocupada(true); letreiro.Text = "Entrando..."; Dizer("", false); }
        public SecureString Digitado() { if (Senha == null) return new SecureString(); if (vendo) Senha.Password = Vista.Text; SecureString s = Senha.SecurePassword.Copy(); s.MakeReadOnly(); return s; }
        public void Limpar() { if (Senha == null) return; Senha.Clear(); Vista.Clear(); }
        public void Tremer()
        {
            if (campoSenha == null || Tema.Ms < 1) return; DoubleAnimationUsingKeyFrames d = new DoubleAnimationUsingKeyFrames(); d.FillBehavior = FillBehavior.Stop; double[] v = { -12, 11, -8, 6, -3, 0 }; for (int i = 0; i < v.Length; i++) d.KeyFrames.Add(new EasingDoubleKeyFrame(v[i], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(65 * (i + 1))), Tema.Suave)); treme.BeginAnimation(TranslateTransform.XProperty, d);
        }
    }

    // ---------- Conferencia da senha ----------
    public static class Chaveiro
    {
        [DllImport("advapi32.dll", EntryPoint = "LogonUserW", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool LogonUser(string nome, string dominio, IntPtr senha, int tipo, int prov, out IntPtr ficha);
        // 0 certa, 1 errada, 2 conta trancada ou senha vencida, 3 o Windows nao conseguiu conferir
        public static int DoWindows(SecureString s)
        {
            IntPtr p = Marshal.SecureStringToGlobalAllocUnicode(s);
            try
            {
                using (WindowsIdentity eu = WindowsIdentity.GetCurrent())
                {
                    string[] n = eu.Name.Split('\\'); string dom = n.Length > 1 ? n[0] : ".", nome = n[n.Length - 1]; int e = Tentar(nome, dom, p, eu.User, s.Length == 0); if (e == 0 || s.Length == 0) return Traduzir(e);
                    foreach (string m in Emails()) { int e2 = Tentar(m, "MicrosoftAccount", p, eu.User, false); if (e2 == 0) return 0; } return Traduzir(e);
                }
            }
            finally { Marshal.ZeroFreeGlobalAllocUnicode(p); }
        }
        static int Traduzir(int e) { return e == 0 ? 0 : e == 1326 ? 1 : e == 1909 || e == 1330 || e == 1907 || e == 1331 || e == 1793 ? 2 : 3; }
        static int Tentar(string nome, string dom, IntPtr senha, SecurityIdentifier eu, bool vazia)
        {
            int e = 0; foreach (int tipo in new[] { 2, 3 })
            {
                IntPtr f; if (LogonUser(nome, dom, senha, tipo, 0, out f)) { try { using (WindowsIdentity q = new WindowsIdentity(f)) return q.User != null && q.User.Equals(eu) ? 0 : 1326; } finally { Nat.CloseHandle(f); } }
                e = Marshal.GetLastWin32Error(); if (vazia && e == 1327) return 0; // o Windows so responde isto a uma conta que nao tem senha
                if (e != 1385) return e; // 1385: este tipo de entrada nao e permitido para a conta; tenta o outro
            }
            return e;
        }
        static List<string> Emails() { List<string> l = new List<string>(); try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\IdentityCRL\UserExtendedProperties")) if (k != null) foreach (string n in k.GetSubKeyNames()) if (n.Contains("@") && l.Count < 2) l.Add(n); } catch (Exception) { } return l; }

        // PIN da barra: fica fora do config.json (que pode ser copiado para outros PCs) e so como resumo, nunca o numero
        static string Arq { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BarraLateral", "pin.dat"); } }
        const int VOLTAS = 60000;
        // As tentativas erradas ficam guardadas: fechar e abrir a tela de novo nao zera a espera
        static string Erradas { get { return Path.Combine(Path.GetDirectoryName(Arq), "tentativas.dat"); } }
        public static void Errou(int n, DateTime ate) { try { if (n == 0) { File.Delete(Erradas); return; } Directory.CreateDirectory(Path.GetDirectoryName(Arq)); File.WriteAllText(Erradas, n + "|" + ate.ToUniversalTime().Ticks); } catch (Exception) { } }
        public static int Errados(out DateTime ate)
        {
            ate = DateTime.MinValue; try { if (!File.Exists(Erradas)) return 0; string[] t = File.ReadAllText(Erradas).Split('|'); int n = int.Parse(t[0]); if (DateTime.UtcNow - File.GetLastWriteTimeUtc(Erradas) > TimeSpan.FromHours(12)) return 0; DateTime q = new DateTime(long.Parse(t[1]), DateTimeKind.Utc).ToLocalTime(); if (q > DateTime.Now) { ate = q; if (ate > DateTime.Now.AddSeconds(300)) ate = DateTime.Now.AddSeconds(300); } return Math.Max(0, Math.Min(1000, n)); } catch (Exception) { return 0; }
        }
        public static bool TemPin { get { try { return File.Exists(Arq) && File.ReadAllText(Arq).Split('|').Length == 4; } catch (Exception) { return false; } } }
        static byte[] Resumo(SecureString s, byte[] sal, int voltas)
        {
            IntPtr p = Marshal.SecureStringToGlobalAllocUnicode(s); byte[] b = new byte[s.Length * 2];
            try { Marshal.Copy(p, b, 0, b.Length); using (Rfc2898DeriveBytes r = new Rfc2898DeriveBytes(b, sal, voltas)) return r.GetBytes(32); } finally { Array.Clear(b, 0, b.Length); Marshal.ZeroFreeGlobalAllocUnicode(p); }
        }
        public static bool GuardarPin(SecureString s)
        {
            try { byte[] sal = new byte[16]; using (RandomNumberGenerator g = RandomNumberGenerator.Create()) g.GetBytes(sal); Directory.CreateDirectory(Path.GetDirectoryName(Arq)); File.WriteAllText(Arq, "1|" + VOLTAS + "|" + Convert.ToBase64String(sal) + "|" + Convert.ToBase64String(Resumo(s, sal, VOLTAS))); return true; }
            catch (Exception e) { Registro.Erro("guardar pin", e); return false; }
        }
        public static int DoPin(SecureString s)
        {
            try { string[] t = File.ReadAllText(Arq).Split('|'); byte[] q = Convert.FromBase64String(t[3]), m = Resumo(s, Convert.FromBase64String(t[2]), int.Parse(t[1])); int d = q.Length ^ m.Length; for (int i = 0; i < q.Length && i < m.Length; i++) d |= q[i] ^ m[i]; return d == 0 && q.Length == 32 ? 0 : 1; }
            catch (Exception e) { Registro.Erro("ler pin", e); return 3; }
        }
    }

    // Um preto simples em todos os monitores, pronto em instantes, para a area de trabalho nao aparecer antes da tela de login
    public static class Preto
    {
        delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct CLASSE { public uint style; public WndProc proc; public int a, b; public IntPtr inst, icone, cursor, fundo; public string menu, nome; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClass(ref CLASSE c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateWindowEx(int ex, string cls, string nome, uint est, int x, int y, int w, int h, IntPtr pai, IntPtr menu, IntPtr inst, IntPtr p);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DefWindowProc(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool UpdateWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int n);
        [DllImport("gdi32.dll")] static extern IntPtr GetStockObject(int n);
        static WndProc proc; static IntPtr pano;
        public static void Abrir()
        {
            if (pano != IntPtr.Zero) return; SetProcessDPIAware(); if (proc == null) { proc = DefWindowProc; CLASSE c = new CLASSE(); c.proc = proc; c.fundo = GetStockObject(4); c.nome = "BarraLateralPreto"; RegisterClass(ref c); }
            pano = CreateWindowEx(0x08000088, "BarraLateralPreto", "", 0x90000000, GetSystemMetrics(76), GetSystemMetrics(77), GetSystemMetrics(78), GetSystemMetrics(79), IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); if (pano != IntPtr.Zero) UpdateWindow(pano);
        }
        public static void Subir() { if (pano != IntPtr.Zero) Nat.SetWindowPos(pano, new IntPtr(-1), 0, 0, 0, 0, 0x13); }
        public static void Fechar() { if (pano == IntPtr.Zero) return; DestroyWindow(pano); pano = IntPtr.Zero; }
    }

    // ---------- A janela ----------
    public class TelaLogin : Window
    {
        delegate bool MonProc(IntPtr m, IntPtr dc, IntPtr r, IntPtr d);
        [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr r, MonProc p, IntPtr d);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint cor, byte alfa, uint f);
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr OpenInputDesktop(uint f, bool herda, uint acesso);
        [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr d);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetUserObjectInformationW")] static extern bool GetUserObjectInformation(IntPtr h, int i, StringBuilder s, int n, out int preciso);
        [DllImport("wtsapi32.dll")] static extern bool WTSRegisterSessionNotification(IntPtr h, int f);
        [DllImport("wtsapi32.dll")] static extern bool WTSUnRegisterSessionNotification(IntPtr h);
        [DllImport("powrprof.dll")] static extern int CallNtPowerInformation(int nivel, IntPtr a, int na, out uint b, int nb);

        public const string ABERTO = "BarraLateral_LoginAberto"; static readonly IntPtr FRENTE = new IntPtr(-1);
        static TelaLogin viva; static bool abrindo; static DispatcherTimer ocio;
        public static bool Trancada { get { return viva != null && viva.deVerdade; } }
        // Nada da barra abre ou vem para a frente enquanto a senha nao for aceita
        public static bool Fechada { get { return abrindo && abreDeVerdade || viva != null && viva.deVerdade && !viva.saindo; } }
        static bool abreDeVerdade; bool saindo;

        readonly bool deVerdade; readonly List<Window> todas = new List<Window>(); readonly List<RECT> onde = new List<RECT>(); CenaLogin cena; DispatcherTimer segundo, guarda; IntPtr h; static EventWaitHandle aberto; // fica aberto ate o fim: um guarda que nasce atrasado ainda ve o sinal
        bool liberada, conferindo, sessao, avisado, fora, vazioJa; int erros, perdeu, modo; DateTime espera, pediu; string certeza; DateTime certezaAte;

        // Usada por todo botao de bloquear da barra
        public static void Trancar() { if (!Tema.C.Login.Ligada) { Nat.LockWorkStation(); return; } Abrir(true); }
        public static void Previa() { Abrir(false); }
        // O principal vem primeiro
        public static List<RECT> Monitores()
        {
            List<RECT> m = new List<RECT>(); int pri = 0; EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr q, IntPtr dc, IntPtr r, IntPtr x) { MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); if (Nat.GetMonitorInfo(q, ref mi)) { if (mi.rcMonitor.Left == 0 && mi.rcMonitor.Top == 0) pri = m.Count; m.Add(mi.rcMonitor); } return true; }, IntPtr.Zero);
            if (pri > 0) { RECT p = m[pri]; m.RemoveAt(pri); m.Insert(0, p); } return m;
        }
        // Ao suspender: a tela ja esta fechada quando o PC acorda
        public static void Dormir() { LoginConf l = Tema.C.Login; if (!l.Ligada || !l.AoLigar || viva != null && viva.deVerdade || abrindo) return; Preto.Abrir(); Trancar(); }
        static void Abrir(bool deVerdade)
        {
            if (viva != null) { if (viva.deVerdade || !deVerdade) return; viva.Soltar(null); } if (abrindo) return; abrindo = true; abreDeVerdade = deVerdade; Dispatcher d = Dispatcher.CurrentDispatcher; Color f = Tema.Fundo, ac = Tema.Ac;
            List<RECT> m = Monitores(); if (m.Count == 0) { abrindo = false; Preto.Fechar(); Avisar(); if (deVerdade) Nat.LockWorkStation(); return; } RECT p = m[0]; if (!deVerdade) m.RemoveRange(1, m.Count - 1);
            bool foi = false; Action<BitmapSource, BitmapSource> abre = delegate(BitmapSource a, BitmapSource b)
            {
                if (foi) { TelaLogin v = viva; if (a != null && v != null && v.deVerdade == deVerdade && !v.liberada && !v.ajustando && v.semImagem && (v.vivo == null || v.vivo.Quadros == 0)) { v.semImagem = false; foreach (CenaLogin c in v.cenas) c.Imagem(a, b); } return; } foi = true; abrindo = false;
                try { TelaLogin n = new TelaLogin(deVerdade, m, a, b); n.semImagem = a == null; n.Mostrar(); } catch (Exception e) { Registro.Erro("tela de login", e); viva = null; Teclado.Prender(false); Preto.Fechar(); Avisar(); if (deVerdade) Nat.LockWorkStation(); } // sem a tela bonita, vale a do Windows
            };
            ThreadPool.QueueUserWorkItem(delegate { BitmapSource a = null, b = null; try { FundoLogin.Preparar(p.Right - p.Left, p.Bottom - p.Top, false, f, ac, out a, out b); } catch (Exception e) { Registro.Erro("fundo do login", e); } d.BeginInvoke(new Action(delegate { abre(a, b); })); });
            DispatcherTimer t = new DispatcherTimer(); t.Interval = TimeSpan.FromSeconds(2.5); t.Tick += delegate { t.Stop(); abre(null, null); }; t.Start(); // um disco lento nao pode atrasar o bloqueio
        }

        public static Action Pronta, Saiu; static void Avisar() { Action a = Pronta; Pronta = null; if (a != null) Dispatcher.CurrentDispatcher.BeginInvoke(a, DispatcherPriority.Background); }
        public static void PorCima() { Preto.Subir(); if (viva != null) foreach (Window w in viva.todas) Nat.SetWindowPos(new WindowInteropHelper(w).Handle, FRENTE, 0, 0, 0, 0, 0x13); }
        static Window Casca(Window w) { w.WindowStyle = WindowStyle.None; w.ResizeMode = ResizeMode.NoResize; w.ShowInTaskbar = false; w.Topmost = true; w.Background = Brushes.Black; w.UseLayoutRounding = true; w.WindowStartupLocation = WindowStartupLocation.Manual; w.Title = "Tela de login"; w.FontFamily = Tema.Fonte; return w; }
        TelaLogin(bool sim, List<RECT> m, BitmapSource nitida, BitmapSource borrada)
        {
            viva = this; deVerdade = sim; modo = Tema.C.Login.Confere; if (modo == 1 && !Chaveiro.TemPin) modo = 0; Casca(this); todas.Add(this); onde.AddRange(m); for (int i = 1; i < m.Count; i++) todas.Add(Extra());
            for (int i = 0; i < todas.Count; i++) Vestir(i, nitida, borrada, true);
            h = new WindowInteropHelper(this).Handle; if (!sim) Aviso();
            PreviewKeyDown += Tecla; PreviewTextInput += delegate(object o, TextCompositionEventArgs e) { if (conferindo || liberada) e.Handled = true; }; PreviewMouseDown += delegate { cena.Revelar(); Dispatcher.BeginInvoke(new Action(cena.Focar), DispatcherPriority.Input); }; Activated += delegate { cena.Focar(); }; Deactivated += delegate { if (!deVerdade && !liberada && IsLoaded) Soltar(null); };
            Closing += delegate(object s, System.ComponentModel.CancelEventArgs e) { if (deVerdade && !liberada) e.Cancel = true; };
        }
        static Window Extra() { Window o = Casca(new Window()); o.ShowActivated = false; o.Cursor = Cursors.Arrow; return o; }
        void Vestir(int i, BitmapSource nitida, BitmapSource borrada, bool nova)
        {
            Window j = todas[i]; IntPtr q = new WindowInteropHelper(j).EnsureHandle(); HwndSource f = HwndSource.FromHwnd(q); f.CompositionTarget.RenderMode = RenderMode.SoftwareOnly; Onze.Reto(q); double k = f.CompositionTarget.TransformToDevice.M11; RECT r = onde[i]; double w = (r.Right - r.Left) / k, a = (r.Bottom - r.Top) / k; j.Left = r.Left / k; j.Top = r.Top / k; j.Width = w; j.Height = a;
            CenaLogin c = new CenaLogin(w, a, nitida, borrada, i > 0, false); j.Content = c.Raiz; while (cenas.Count <= i) cenas.Add(c); cenas[i] = c; if (vivo != null) vivo.Repetir(); if (i == 0) { cena = c; c.Entrar = Tentar; c.PeloWindows = delegate { Windows("botao"); }; c.Energia = Energia; }
            if (nova) { f.AddHook(Camada); Nat.Estilo(q, 0x80000 | Nat.TOOLWINDOW); camada = (Nat.GetWindowLongPtr(q, Nat.EXSTYLE).ToInt64() & 0x80000) != 0; SetLayeredWindowAttributes(q, 0, 0, 2); } Nat.SetWindowPos(q, FRENTE, r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top, 0x10);
        }
        // Ao ligar o PC a resolucao pode mudar com a tela ja aberta, e um monitor pode ser ligado ou desligado: ela se ajusta sem abrir
        void Logo() { Dispatcher.BeginInvoke(new Action(delegate { cena.Focar(); }), DispatcherPriority.Loaded); Dispatcher.BeginInvoke(new Action(delegate { cena.Focar(); }), DispatcherPriority.ContextIdle); } // o campo novo so aceita o cursor depois de montado
        bool ajustando, semImagem; readonly List<CenaLogin> cenas = new List<CenaLogin>();
        bool Mudou()
        {
            List<RECT> m = Monitores(); if (m.Count == 0) return false; bool igual = m.Count == onde.Count; for (int i = 0; igual && i < m.Count; i++) { RECT a = m[i], b = onde[i]; igual = a.Left == b.Left && a.Top == b.Top && a.Right == b.Right && a.Bottom == b.Bottom; } if (igual || ajustando) return false;
            ajustando = true; Anotar("a tela mudou para " + (m[0].Right - m[0].Left) + "x" + (m[0].Bottom - m[0].Top) + ", " + m.Count + " monitor(es)"); onde.Clear(); onde.AddRange(m); while (todas.Count > m.Count) { Window o = todas[todas.Count - 1]; todas.RemoveAt(todas.Count - 1); cenas.RemoveAt(cenas.Count - 1); o.Close(); }
            for (int i = 0; i < m.Count; i++) { bool nova = i >= todas.Count; if (nova) todas.Add(Extra()); Vestir(i, null, null, nova); if (nova) { todas[i].Show(); SetLayeredWindowAttributes(new WindowInteropHelper(todas[i]).Handle, 0, 255, 2); } } Logo(); // cobre tudo na hora; a imagem chega em seguida
            RECT p = m[0]; Color f = Tema.Fundo, ac = Tema.Ac; ThreadPool.QueueUserWorkItem(delegate
            {
                BitmapSource a = null, b = null; try { FundoLogin.Preparar(p.Right - p.Left, p.Bottom - p.Top, false, f, ac, out a, out b); } catch (Exception e) { Registro.Erro("fundo do login", e); }
                Dispatcher.BeginInvoke(new Action(delegate { ajustando = false; if (liberada) return; bool tinha = cena.Escondida; for (int i = 0; i < todas.Count; i++) Vestir(i, a, b, false); if (!tinha) cena.Revelar(); if (conferindo) cena.Ocupada(true); Logo(); }));
            });
            return true;
        }
        // O WPF tira a opacidade das janelas comuns sempre que o estilo muda; aqui ela e mantida
        IntPtr Camada(IntPtr q, int m, IntPtr w, IntPtr l, ref bool ok) { if (m == 0x7C && unchecked((int)w.ToInt64()) == Nat.EXSTYLE) { Marshal.WriteInt32(l, 4, Marshal.ReadInt32(l, 4) | 0x80000); ok = true; } return IntPtr.Zero; }
        bool camada, naMesa; DateTime nasceu; PapelVivo vivo;
        void Aviso()
        {
            Border b = new Border(); b.CornerRadius = new CornerRadius(14); b.Background = Tema.B(Tema.Fundo); b.Padding = new Thickness(16, 9, 16, 10); b.HorizontalAlignment = HorizontalAlignment.Center; b.VerticalAlignment = VerticalAlignment.Top; b.Margin = new Thickness(0, 22, 0, 0); b.Child = Ui.Texto("Prévia: o PC não está bloqueado. Esc para sair.", 15, Tema.Tinta, false); b.IsHitTestVisible = false; cena.Raiz.Children.Add(b);
        }
        void Mostrar()
        {
            if (deVerdade)
            {
                DateTime falta; erros = Chaveiro.Errados(out falta); if (falta > DateTime.Now) espera = falta; Entrada.NaTela(); Sentinela(true); Teclado.Prender(true); if (aberto == null) aberto = new EventWaitHandle(false, EventResetMode.ManualReset, ABERTO); aberto.Reset(); if (modo != 3) { int eu = Process.GetCurrentProcess().Id; ThreadPool.QueueUserWorkItem(delegate { try { ProcessStartInfo i = new ProcessStartInfo(Sistema.Programa, "/vigialogin " + eu); i.UseShellExecute = false; i.CreateNoWindow = true; using (Process.Start(i)) { } } catch (Exception e) { Registro.Erro("guarda do login", e); } }); }
                try { avisado = WTSRegisterSessionNotification(h, 0); } catch (Exception) { } HwndSource.FromHwnd(h).AddHook(Ouvir); guarda = new DispatcherTimer(DispatcherPriority.Input); guarda.Interval = TimeSpan.FromMilliseconds(250); guarda.Tick += delegate { Vigiar(); }; guarda.Start(); Anotar("aberta, modo " + modo + (camada ? "" : ", sem esmaecer") + ", " + (Entrada.TemMesa ? "" : "antes da area de trabalho, ") + (int)(DateTime.Now - Process.GetCurrentProcess().StartTime).TotalMilliseconds + " ms depois de a barra iniciar");
            }
            if (Tema.C.Login.ImagemTipo == 3) vivo = new PapelVivo(Dispatcher, delegate(BitmapSource a, BitmapSource b) { foreach (CenaLogin c in cenas) c.AoVivo(a, b); });
            segundo = new DispatcherTimer(); segundo.Interval = TimeSpan.FromMilliseconds(500); segundo.Tick += delegate { cena.Hora(); Contar(); }; segundo.Start();
            for (int i = todas.Count - 1; i >= 0; i--) todas[i].Show(); Activate(); Frente.Trazer(h); cena.Focar(); nasceu = DateTime.Now; Mover(true, delegate { Preto.Fechar(); Camuflar(); Adiantar(); });
        }
        // O papel animado precisa da area de trabalho para existir. Com a tela ja cobrindo tudo, ela comeca a carregar por baixo
        void Adiantar()
        {
            if (!deVerdade || Pronta == null || Entrada.TemMesa || Tema.C.Login.ImagemTipo != 3 || !Tema.C.Login.VivoCedo) return; DispatcherTimer t = new DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(500);
            t.Tick += delegate { t.Stop(); if (liberada || !NaMesa()) return; nasceu = DateTime.Now; Anotar("papel animado: a area de trabalho comeca a carregar atras da tela"); Entrada.Mesa(); }; t.Start();
        }
        // As outras janelas da barra ficam invisiveis e sem receber cliques enquanto a tela esta fechada
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr mod, Evento p, uint pid, uint th, uint f);
        [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
        delegate void Evento(IntPtr g, uint e, IntPtr h, int o, int f, uint th, uint t);
        readonly HashSet<IntPtr> camufladas = new HashSet<IntPtr>(); readonly List<IntPtr> sentinelas = new List<IntPtr>(); Evento aoAparecer;
        bool Minha(IntPtr j) { foreach (Window w in todas) if (new WindowInteropHelper(w).Handle == j) return true; return false; }
        void Camuflar()
        {
            if (!deVerdade || saindo) return; uint eu = (uint)Process.GetCurrentProcess().Id; List<IntPtr> l = new List<IntPtr>(); Nat.EnumWindows(delegate(IntPtr j, IntPtr x) { uint p; Nat.GetWindowThreadProcessId(j, out p); if (p == eu && Nat.IsWindowVisible(j) && !camufladas.Contains(j)) l.Add(j); return true; }, IntPtr.Zero);
            foreach (IntPtr j in l) { int f; if (Minha(j) || Nat.DwmGetWindowAttribute(j, 14, out f, 4) != 0 || f != 0) continue; int v = 1; if (DwmSetWindowAttribute(j, 13, ref v, 4) == 0) camufladas.Add(j); }
        }
        void Descobrir() { foreach (IntPtr j in camufladas) { int v = 0; DwmSetWindowAttribute(j, 13, ref v, 4); } camufladas.Clear(); }
        // Uma janela que tenta passar na frente e coberta na hora, sem esperar a proxima conferida
        void Sentinela(bool sim)
        {
            if (!sim) { foreach (IntPtr g in sentinelas) UnhookWinEvent(g); sentinelas.Clear(); return; }
            aoAparecer = delegate(IntPtr g, uint e, IntPtr j, int o, int f, uint th, uint t) { if (saindo || o != 0 || j == IntPtr.Zero || Minha(j)) return; Subir(); Camuflar(); }; foreach (uint e in new uint[] { 3, 0x8002 }) sentinelas.Add(SetWinEventHook(e, e, IntPtr.Zero, aoAparecer, 0, 0, 0));
        }
        void Subir() { foreach (Window w in todas) Nat.SetWindowPos(new WindowInteropHelper(w).Handle, FRENTE, 0, 0, 0, 0, 0x13); }
        // Entrada e saida mexem so na janela pronta: nada e redesenhado
        void Mover(bool entra, Action fim)
        {
            double ms = Tema.Ms < 1 ? 0 : Math.Max(180, Math.Min(460, Tema.Ms * .5)); if (entra && !camada) ms = 0; bool sobe = !entra && (Tema.C.Login.Saida == 1 || !camada); Stopwatch s = Stopwatch.StartNew(); int passo = 0; EventHandler q = null;
            q = delegate
            {
                double t = ms <= 0 ? 1 : Math.Min(1, s.Elapsed.TotalMilliseconds / ms); if (entra && passo++ < 2 && t < 1) { s.Restart(); t = 0; } double e = 1 - Math.Pow(1 - t, 3);
                for (int i = 0; i < todas.Count; i++) { IntPtr j = new WindowInteropHelper(todas[i]).Handle; if (j == IntPtr.Zero) continue; if (sobe) { double e2 = t * t * (3 - 2 * t); RECT r = onde[i]; Nat.SetWindowPos(j, IntPtr.Zero, r.Left, r.Top - (int)((r.Bottom - r.Top) * e2), 0, 0, 0x15); } else SetLayeredWindowAttributes(j, 0, (byte)(255 * (entra ? e : 1 - e)), 2); }
                if (t >= 1) { CompositionTarget.Rendering -= q; if (fim != null) fim(); }
            };
            CompositionTarget.Rendering += q; if (!entra) { DispatcherTimer z = new DispatcherTimer(); z.Interval = TimeSpan.FromMilliseconds(ms + 700); z.Tick += delegate { z.Stop(); if (fim != null) fim(); }; z.Start(); } // se a tela parar de desenhar, a janela sai mesmo assim
        }

        void Tecla(object s, KeyEventArgs e)
        {
            if (conferindo || liberada) { e.Handled = true; return; } if (e.Key == Key.None) return; cena.Revelar(); Key k = e.Key == Key.System ? e.SystemKey : e.Key; if (k == Key.Escape) { e.Handled = true; if (!deVerdade) Soltar(null); else { cena.Limpar(); cena.Dizer("", false); } } else if (k == Key.Enter) { e.Handled = true; Tentar(); } else if (k == Key.F4 && e.Key == Key.System) e.Handled = true; else if (k == Key.CapsLock || modo < 2) Dispatcher.BeginInvoke(new Action(Maiusculas), DispatcherPriority.Background);
        }
        void Maiusculas() { bool c = modo == 0 && Keyboard.IsKeyToggled(Key.CapsLock); if (c && cena.Dito == "") cena.Dizer("Caps Lock ligado", false); else if (!c && cena.Dito == "Caps Lock ligado") cena.Dizer("", false); }

        void Contar() { if (espera == DateTime.MinValue) return; double f = (espera - DateTime.Now).TotalSeconds; if (f <= 0) { espera = DateTime.MinValue; cena.Dizer("Pode tentar de novo", false); } else cena.Dizer("Espere " + Math.Ceiling(f) + " s", true); }
        void Tentar()
        {
            if (liberada || conferindo || espera != DateTime.MinValue) return; if (modo == 3) { Soltar("sem senha"); return; } if (modo == 2) { Windows("entrar"); return; }
            SecureString s = cena.Digitado(); if (s.Length == 0 && (modo == 1 || vazioJa)) { s.Dispose(); cena.Dizer(modo == 1 ? "Digite o PIN" : "Digite a senha", false); cena.Focar(); return; } if (s.Length == 0) vazioJa = true;
            conferindo = true; cena.Ocupada(true); int m = modo; ThreadPool.QueueUserWorkItem(delegate
            {
                int r = 3; try { r = m == 1 ? Chaveiro.DoPin(s) : Chaveiro.DoWindows(s); } catch (Exception e) { Registro.Erro("conferir senha", e); } bool vazia = s.Length == 0; s.Dispose(); Dispatcher.BeginInvoke(new Action(delegate { Resposta(r, vazia); }));
            });
        }
        void Resposta(int r, bool vazia)
        {
            conferindo = false; if (liberada) return; cena.Limpar(); if (r == 0) { if (deVerdade) Chaveiro.Errou(0, DateTime.MinValue); if (!deVerdade) { cena.Ocupada(false); cena.Dizer(modo == 1 ? "PIN certo" : "Senha certa", false); DispatcherTimer t = new DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(700); t.Tick += delegate { t.Stop(); Soltar(null); }; t.Start(); } else Soltar("senha certa"); return; }
            cena.Ocupada(false); cena.Tremer(); if (vazia) { cena.Dizer("Digite a senha", false); return; } erros++; if (deVerdade) { Chaveiro.Errou(erros, DateTime.Now); Anotar("tentativa " + erros + " recusada, motivo " + r); }
            if (r == 1 && erros >= 5) { espera = DateTime.Now.AddSeconds(Math.Min(300, 30 * (erros - 4))); if (deVerdade) Chaveiro.Errou(erros, espera); Contar(); } else cena.Dizer(r == 1 ? (modo == 1 ? "PIN errado" : "Senha errada") : r == 2 ? "Conta com restrição. Entre pelo Windows" : "Não deu para conferir. Entre pelo Windows", true);
        }
        void Energia(string q)
        {
            if (!deVerdade) { cena.Dizer("Na prévia isto não faz nada", false); return; } if (certeza != q || DateTime.Now > certezaAte) { certeza = q; certezaAte = DateTime.Now.AddSeconds(4); cena.Dizer("De novo para " + q, false); return; }
            certeza = null; Anotar(q); if (q == "suspender") Nat.SetSuspendState(false, false, false); else Paineis.Desligar(q == "reiniciar" ? "/r /t 0" : "/s /t 0");
        }

        // O bloqueio do proprio Windows, por cima desta tela. Quando ele abre, esta sai junto.
        void Windows(string por) { if (!deVerdade) { cena.Dizer("Aqui abre a tela do Windows", false); return; } Anotar("tela do Windows: " + por); pediu = DateTime.Now; if (!Nat.LockWorkStation()) { pediu = DateTime.MinValue; cena.Dizer("O Windows não abriu a tela dele", true); } }
        IntPtr Ouvir(IntPtr q, int m, IntPtr w, IntPtr l, ref bool ok) { if (m == 0x02B1) { int c = w.ToInt32(); if (c == 7) sessao = true; else if (c == 8 && sessao) { sessao = false; fora = false; Soltar("Windows"); } } return IntPtr.Zero; }
        // Ctrl+Alt+Del e o unico atalho que nenhum programa segura: ele troca a area de trabalho inteira
        static bool NaMesa() { IntPtr d = OpenInputDesktop(0, false, 1); if (d == IntPtr.Zero) return false; try { int n; StringBuilder s = new StringBuilder(64); return !GetUserObjectInformation(d, 2, s, 128, out n) || s.ToString().Equals("Default", StringComparison.OrdinalIgnoreCase); } finally { CloseDesktop(d); } }
        void Vigiar()
        {
            if (liberada) return; if (!NaMesa()) { if (naMesa) fora = true; return; } naMesa = true; if (sessao) return; Camuflar(); if (Mudou()) return;
            if (fora) { fora = false; if (!avisado && (DateTime.Now - pediu).TotalHours < 24 && pediu != DateTime.MinValue) { Soltar("Windows"); return; } if (modo != 3) { Windows("volta do Ctrl+Alt+Del"); return; } } if (!avisado && !fora && pediu != DateTime.MinValue && (DateTime.Now - pediu).TotalSeconds > 6) pediu = DateTime.MinValue;
            IntPtr f = Nat.GetForegroundWindow(); foreach (Window w in todas) Nat.SetWindowPos(new WindowInteropHelper(w).Handle, FRENTE, 0, 0, 0, 0, 0x13); if (f == h) { perdeu = 0; return; } if (f == IntPtr.Zero) { Frente.Trazer(h); return; } uint pid; Nat.GetWindowThreadProcessId(f, out pid);
            if (modo != 3 && f != IntPtr.Zero && Janelas.NomeExe(pid) == "taskmgr.exe") { Windows("Gerenciador de Tarefas"); return; } perdeu++; Frente.Trazer(h); if (perdeu >= ((DateTime.Now - nasceu).TotalSeconds < 45 ? 80 : 16) && modo != 3) { perdeu = 0; Windows("outra janela ficou na frente"); }
        }

        void Soltar(string como)
        {
            if (liberada) return; liberada = true; Preto.Fechar(); if (como != null && deVerdade) Anotar("liberada: " + como); if (segundo != null) segundo.Stop(); if (guarda != null) guarda.Stop(); if (deVerdade) { if (aberto != null) aberto.Set(); if (avisado) try { WTSUnRegisterSessionNotification(h); } catch (Exception) { } } cena.Limpar(); if (deVerdade && (Pronta != null || !Entrada.TemMesa)) Esperar(); else Sair();
        }
        // Ao ligar o PC, a area de trabalho carrega atras desta tela, que so sai quando ela esta pronta
        void Esperar()
        {
            cena.Entrando(); Entrada.Mesa(); Stopwatch s = Stopwatch.StartNew(), b = new Stopwatch(); DispatcherTimer t = new DispatcherTimer(DispatcherPriority.Input); t.Interval = TimeSpan.FromMilliseconds(80);
            t.Tick += delegate { Camuflar(); Subir(); if (!b.IsRunning) { if (!Entrada.TemMesa && s.Elapsed.TotalSeconds < 15) return; Avisar(); b.Start(); } else if (b.ElapsedMilliseconds > 900) { t.Stop(); Anotar("area de trabalho pronta em " + s.ElapsedMilliseconds + " ms"); Sair(); } }; t.Start();
        }
        void Sair()
        {
            saindo = true; if (deVerdade) { Teclado.Prender(false); Sentinela(false); Descobrir(); if (Saiu != null) Saiu(); Subir(); } foreach (Window w in todas) Nat.Estilo(new WindowInteropHelper(w).Handle, Nat.TRANSPARENT); bool ja = false; // ja nao recebe cliques enquanto some
            Mover(false, delegate { if (ja) return; ja = true; if (vivo != null) { vivo.Parar(); vivo = null; } foreach (Window w in todas) { w.Content = null; w.Close(); } if (viva == this) viva = null; if (deVerdade) FundoTela.Repintar(); Medidor.Aliviar(); });
        }
        public static void Anotar(string t) { try { string a = Path.Combine(Registro.Diario, "login.txt"); FileInfo f = new FileInfo(a); if (f.Exists && f.Length > 20000) f.Delete(); File.AppendAllText(a, DateTime.Now.ToString("dd/MM HH:mm:ss") + "  " + t + "\r\n"); } catch (Exception) { } }

        // Segundo processo, vivo so enquanto a tela esta fechada: se a barra cair, o Windows tranca de verdade
        public static void Guardar(int pid)
        {
            try { using (EventWaitHandle e = new EventWaitHandle(false, EventResetMode.ManualReset, ABERTO)) using (Process p = Process.GetProcessById(pid)) { while (!e.WaitOne(300)) if (p.HasExited) { if (e.WaitOne(0)) return; Anotar("a barra fechou com a tela trancada: bloqueio do Windows"); Nat.LockWorkStation(); return; } } }
            catch (ArgumentException) { Nat.LockWorkStation(); } catch (Exception x) { Registro.Erro("guarda do login", x); Nat.LockWorkStation(); }
        }

        // Bloqueio por falta de uso. Video, jogo em tela cheia e "manter acordado" contam como uso.
        public static void Ocio()
        {
            LoginConf l = Tema.C.Login; if (!l.Ligada || l.Ociosa <= 0) { if (ocio != null) ocio.Stop(); return; }
            if (ocio == null) { ocio = new DispatcherTimer(DispatcherPriority.Background); ocio.Interval = TimeSpan.FromSeconds(10); ocio.Tick += delegate { uint e; if (viva == null && Fluidez.Parado >= Tema.C.Login.Ociosa * 60 && !MenuDesk.Cheia && (CallNtPowerInformation(16, IntPtr.Zero, 0, out e, 4) != 0 || (e & 2) == 0)) Trancar(); }; } ocio.Start();
        }
        // Chamado pelos scripts da pasta "Tela de login". "Pelo Windows" traria de volta a tela que a pessoa quer pular.
        public static void AoIniciar(Config c, bool sim) { c.Login.AoLigar = sim; if (sim) { c.Login.Ligada = true; if (c.Login.Confere == 2) c.Login.Confere = Chaveiro.TemPin ? 1 : 0; } c.Salvar(); }
        public static bool WindowsPula { get { try { using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon")) return k != null && Convert.ToString(k.GetValue("AutoAdminLogon")) == "1"; } catch (Exception) { return false; } } }
        // Verdade so nos primeiros minutos da sessao: a barra tambem reabre sozinha em outros momentos
        public static bool SessaoNova() { try { IntPtr t = BarraWindows.FindWindow("Shell_TrayWnd", null); if (t == IntPtr.Zero) return true; uint d; Nat.GetWindowThreadProcessId(t, out d); using (Process p = Process.GetProcessById((int)d)) return (DateTime.Now - p.StartTime).TotalMinutes < 4; } catch (Exception) { } return false; } // so o explorer dono da area de trabalho conta: abrir uma pasta cria outros
    }
}
