// A capivara que danca com a musica (desenho original), o anel de som e a leitura de GIF.
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace BarraLateral
{
    public interface IDanca { void Quadro(double t, double som, bool tocando); }

    public class Capivara : Viewbox, IDanca
    {
        readonly RotateTransform cabeca = new RotateTransform(0, 100, 104), bracoE = new RotateTransform(0, 58, 122), bracoD = new RotateTransform(0, 142, 122); readonly TranslateTransform pulo = new TranslateTransform(), notaA = new TranslateTransform(), notaB = new TranslateTransform(); readonly ScaleTransform amassa = new ScaleTransform(1, 1, 100, 176); readonly UIElement[] abertos, felizes, notas; bool antes = true; double fase, ultimo;
        static Brush C(string c) { return Tema.B(Tema.Cor(c)); }
        static Path F(string d, Brush f, Brush s, double t) { Path p = new Path(); p.Data = Geometry.Parse(d); p.Fill = f; p.Stroke = s; p.StrokeThickness = t; p.StrokeStartLineCap = p.StrokeEndLineCap = PenLineCap.Round; return p; }
        static Ellipse E(double x, double y, double rx, double ry, Brush f) { Ellipse e = new Ellipse(); e.Width = rx * 2; e.Height = ry * 2; e.Fill = f; Canvas.SetLeft(e, x - rx); Canvas.SetTop(e, y - ry); return e; }
        static Rectangle R(double x, double y, double w, double h, double r, Brush f) { Rectangle q = new Rectangle(); q.Width = w; q.Height = h; q.RadiusX = q.RadiusY = r; q.Fill = f; Canvas.SetLeft(q, x); Canvas.SetTop(q, y); return q; }
        static Canvas G(Transform t) { Canvas c = new Canvas(); c.RenderTransform = t; return c; }

        public Capivara()
        {
            Brush pelo = C("#b98258"), claro = C("#d3a577"), escuro = C("#8a5a3a"), foc = C("#75492e"), ac = Tema.B(Tema.Ac), preto = C("#2b1a14"); Canvas tudo = new Canvas(); tudo.Width = 200; tudo.Height = 184;
            tudo.Children.Add(E(100, 177, 58, 6, Tema.B(Color.FromArgb(70, 0, 0, 0)))); TransformGroup tc = new TransformGroup(); tc.Children.Add(amassa); tc.Children.Add(pulo); Canvas corpo = G(tc);
            corpo.Children.Add(E(74, 171, 18, 9, foc)); corpo.Children.Add(E(126, 171, 18, 9, foc)); corpo.Children.Add(R(46, 92, 108, 82, 40, pelo)); corpo.Children.Add(E(100, 144, 33, 27, claro));
            Canvas be = G(bracoE), bd = G(bracoD); be.Children.Add(R(46, 116, 20, 38, 10, escuro)); bd.Children.Add(R(134, 116, 20, 38, 10, escuro)); corpo.Children.Add(be); corpo.Children.Add(bd);
            Canvas ca = G(cabeca); ca.Children.Add(E(64, 32, 11, 11, escuro)); ca.Children.Add(E(136, 32, 11, 11, escuro)); ca.Children.Add(E(64, 34, 5, 5, claro)); ca.Children.Add(E(136, 34, 5, 5, claro)); ca.Children.Add(R(48, 28, 104, 82, 36, pelo));
            ca.Children.Add(R(66, 66, 68, 42, 20, escuro)); ca.Children.Add(E(87, 78, 4.5, 3.5, foc)); ca.Children.Add(E(113, 78, 4.5, 3.5, foc)); ca.Children.Add(F("M90 93 Q95 99 100 93 Q105 99 110 93", null, foc, 3.2)); ca.Children.Add(E(62, 78, 6, 4, C("#e59a86"))); ca.Children.Add(E(138, 78, 6, 4, C("#e59a86")));
            abertos = new UIElement[] { E(72, 60, 5.5, 6.5, preto), E(128, 60, 5.5, 6.5, preto), E(74, 57.5, 1.8, 1.8, Brushes.White), E(130, 57.5, 1.8, 1.8, Brushes.White) }; felizes = new UIElement[] { F("M65 62 Q72 53 79 62", null, preto, 3.6), F("M121 62 Q128 53 135 62", null, preto, 3.6) };
            foreach (UIElement u in abertos) ca.Children.Add(u); foreach (UIElement u in felizes) ca.Children.Add(u);
            ca.Children.Add(F("M46 58 C44 6 156 6 154 58", null, Tema.B(Tema.Mix(Tema.Ac, 70, Tema.Sombra)), 7)); ca.Children.Add(R(36, 48, 18, 32, 8, ac)); ca.Children.Add(R(146, 48, 18, 32, 8, ac)); corpo.Children.Add(ca); tudo.Children.Add(corpo);
            Canvas n1 = G(notaA), n2 = G(notaB); n1.Children.Add(F("M14 60 V40 L28 36 V56", null, ac, 3.4)); n1.Children.Add(E(10.5, 60, 4.5, 3.6, ac)); n1.Children.Add(E(24.5, 56, 4.5, 3.6, ac)); n2.Children.Add(F("M184 44 V24 Q186 32 194 33", null, ac, 3.4)); n2.Children.Add(E(180.500, 44, 4.5, 3.6, ac)); notas = new UIElement[] { n1, n2 }; tudo.Children.Add(n1); tudo.Children.Add(n2);
            Child = tudo; Stretch = Stretch.Uniform; Quadro(0, 0, false);
        }
        static void Ver(UIElement[] l, bool v) { foreach (UIElement u in l) u.Visibility = v ? Visibility.Visible : Visibility.Hidden; }
        public void Quadro(double t, double som, bool tocando)
        {
            if (tocando != antes) { antes = tocando; Ver(felizes, tocando); Ver(abertos, !tocando); Ver(notas, tocando); }
            if (!tocando) { cabeca.Angle = bracoE.Angle = bracoD.Angle = 0; pulo.X = pulo.Y = 0; amassa.ScaleX = amassa.ScaleY = 1; ultimo = 0; return; }
            double dt = ultimo > 0 ? Math.Min(.1, t - ultimo) : 0; ultimo = t; fase += dt * 6.6; double f = .35 + .65 * Math.Min(1, som * 1.6), s = Math.Sin(fase), b = Math.Abs(Math.Sin(fase));
            cabeca.Angle = s * 11 * f; pulo.X = s * 5 * f; pulo.Y = -b * 13 * f; amassa.ScaleY = 1 - (1 - b) * .07 * f; amassa.ScaleX = 1 + (1 - b) * .05 * f; bracoE.Angle = 28 + s * 58 * f; bracoD.Angle = -28 + s * 58 * f;
            double q1 = (t * .55) % 1, q2 = (t * .55 + .5) % 1; notaA.Y = -q1 * 34; notaA.X = Math.Sin(q1 * 9) * 5; notas[0].Opacity = Math.Sin(q1 * Math.PI); notaB.Y = -q2 * 30 + 8; notaB.X = Math.Sin(q2 * 9) * 5; notas[1].Opacity = Math.Sin(q2 * Math.PI);
        }
    }

    // GIF ou imagem escolhida pelo usuario: anda so enquanto a musica toca
    public class BonecoImagem : Image, IDanca
    {
        readonly List<BitmapSource> quadros = new List<BitmapSource>(); readonly List<double> fim = new List<double>(); readonly TranslateTransform pulo = new TranslateTransform(); int atual = -1;
        public BonecoImagem(string arq)
        {
            Stretch = Stretch.Uniform; RenderTransform = pulo;
            using (FileStream f = File.OpenRead(arq))
            {
                BitmapDecoder d = BitmapDecoder.Create(f, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad); if (!(d is GifBitmapDecoder) || d.Frames.Count < 2) { BitmapSource b = Icones.Arquivo(arq); quadros.Add(b); Source = b; return; }
                int w = d.Frames[0].PixelWidth, h = d.Frames[0].PixelHeight; double soma = 0; BitmapSource baseq = null; try { w = Math.Max(w, Convert.ToInt32(d.Metadata.GetQuery("/logscrdesc/Width"))); h = Math.Max(h, Convert.ToInt32(d.Metadata.GetQuery("/logscrdesc/Height"))); } catch (Exception) { }
                double z = Math.Min(1, 300.0 / Math.Max(w, h)); int total = Math.Min(160, d.Frames.Count); double peso = w * z * h * z * 4 * total; if (peso > 16e6) z *= Math.Sqrt(16e6 / peso); int pw = Math.Max(1, (int)(w * z)), ph = Math.Max(1, (int)(h * z));
                for (int i = 0; i < d.Frames.Count && i < 160; i++)
                {
                    BitmapFrame q = d.Frames[i]; BitmapMetadata m = q.Metadata as BitmapMetadata; double esp = Ler(m, "/grctlext/Delay", 10) * 10, l = Ler(m, "/imgdesc/Left", 0), t = Ler(m, "/imgdesc/Top", 0); int descarte = (int)Ler(m, "/grctlext/Disposal", 0); if (esp < 20) esp = 100;
                    BitmapSource velho = baseq; DrawingVisual v = new DrawingVisual(); using (DrawingContext c = v.RenderOpen()) { if (velho != null) c.DrawImage(velho, new Rect(0, 0, pw, ph)); c.DrawImage(q, new Rect(l * z, t * z, q.PixelWidth * z, q.PixelHeight * z)); }
                    RenderTargetBitmap r = new RenderTargetBitmap(pw, ph, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); quadros.Add(r); soma += esp; fim.Add(soma); baseq = descarte == 2 ? null : descarte == 3 ? velho : r;
                }
                Source = quadros[0];
            }
        }
        static double Ler(BitmapMetadata m, string q, double p) { try { object o = m == null ? null : m.GetQuery(q); return o == null ? p : Convert.ToDouble(o); } catch (Exception) { return p; } }
        public void Quadro(double t, double som, bool tocando)
        {
            if (quadros.Count < 2) { pulo.Y = tocando ? -Math.Abs(Math.Sin(t * 6.6)) * 10 * (.4 + som) : 0; return; } if (!tocando) return;
            double x = t * 1000 % fim[fim.Count - 1]; int i = 0; while (i < fim.Count - 1 && fim[i] < x) i++; if (i != atual) { atual = i; Source = quadros[i]; }
        }
    }

    // Barrinhas em volta da capa, que respondem ao som
    public class AnelSom : FrameworkElement, IDanca
    {
        const int N = 56; readonly double[] v = new double[N]; readonly Pen pena; double forca; bool vivo;
        public AnelSom() { pena = new Pen(Tema.B(Tema.Ac), 3.4); pena.StartLineCap = pena.EndLineCap = PenLineCap.Round; pena.Freeze(); IsHitTestVisible = false; }
        public void Quadro(double t, double som, bool tocando)
        {
            if (!tocando && !vivo) return; forca += ((tocando ? som : 0) - forca) * .3; double maior = 0;
            for (int i = 0; i < N; i++) { double a = i * Math.PI * 2 / N, alvo = forca * (.35 + .65 * Math.Abs(Math.Sin(a * 3 + t * 2.1) * Math.Cos(a * 5 - t * 3.3) + .35 * Math.Sin(a * 11 + t * 7))); v[i] += (alvo - v[i]) * .35; maior = Math.Max(maior, v[i]); } vivo = tocando || maior > .01; InvalidateVisual();
        }
        protected override void OnRender(DrawingContext d)
        {
            double r = Math.Min(ActualWidth, ActualHeight) / 2, dentro = r * .72, maxi = r * .25; Point c = new Point(ActualWidth / 2, ActualHeight / 2);
            for (int i = 0; i < N; i++) { double a = i * Math.PI * 2 / N - Math.PI / 2, x = Math.Cos(a), y = Math.Sin(a), l = 2 + Math.Min(1, v[i]) * maxi; d.DrawLine(pena, new Point(c.X + x * dentro, c.Y + y * dentro), new Point(c.X + x * (dentro + l), c.Y + y * (dentro + l))); }
        }
    }

    // Medidor circular (processador, memoria, disco)
    public class Anel : FrameworkElement
    {
        public static readonly DependencyProperty ValorProperty = DependencyProperty.Register("Valor", typeof(double), typeof(Anel), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender)); readonly Pen fundo, cheio;
        public Anel(double t) : this(t, Tema.Alto, Tema.Ac) { }
        public Anel(double t, Color f, Color c) { fundo = new Pen(Tema.B(f), t); cheio = new Pen(Tema.B(c), t); cheio.StartLineCap = cheio.EndLineCap = PenLineCap.Round; fundo.Freeze(); cheio.Freeze(); }
        protected override void OnRender(DrawingContext d)
        {
            double v = Math.Max(0, Math.Min(.9999, (double)GetValue(ValorProperty))), r = Math.Min(ActualWidth, ActualHeight) / 2 - cheio.Thickness / 2; Point c = new Point(ActualWidth / 2, ActualHeight / 2); d.DrawEllipse(null, fundo, c, r, r); if (v < .004) return;
            double a = v * Math.PI * 2; StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext x = g.Open()) { x.BeginFigure(new Point(c.X, c.Y - r), false, false); x.ArcTo(new Point(c.X + Math.Sin(a) * r, c.Y - Math.Cos(a) * r), new Size(r, r), 0, v > .5, SweepDirection.Clockwise, true, false); } g.Freeze(); d.DrawGeometry(null, cheio, g);
        }
    }
}
