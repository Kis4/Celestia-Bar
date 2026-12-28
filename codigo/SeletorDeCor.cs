// Escolhedor de cores: um quadro de saturacao e brilho e uma faixa de matizes.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace BarraLateral
{
    public class Quadro : StackPanel
    {
        const double W = 300, H = 150, FAIXA = 18; double h, s, v; readonly Border campo = new Border(); readonly Border mira = Bola(18), marca = Bola(FAIXA + 4);
        public Action<Color> Mudou, Soltou;
        // Cinza, branco e preto nao guardam a matiz: sem isto a bolinha voltaria para o comeco ao redesenhar
        static Color ultima = Colors.Transparent; static double uh, us, uv;

        public Quadro(Color c)
        {
            if (c == ultima) { h = uh; s = us; v = uv; } else Tema.Hsv(c, out h, out s, out v); HorizontalAlignment = HorizontalAlignment.Left; Width = W;
            Canvas a = new Canvas(); a.Width = W; a.Height = H; a.Cursor = Cursors.Cross; a.Children.Add(campo); campo.Width = W; campo.Height = H; campo.CornerRadius = new CornerRadius(12);
            a.Children.Add(Camada(new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), 0))); a.Children.Add(Camada(new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, 90))); a.Children.Add(mira); Children.Add(a);
            Canvas f = new Canvas(); f.Width = W; f.Height = FAIXA; f.Margin = new Thickness(0, 10, 0, 0); f.Cursor = Cursors.Hand; GradientStopCollection g = new GradientStopCollection(); for (int i = 0; i <= 6; i++) g.Add(new GradientStop(Tema.DeHsv(i * 60 % 360, 1, 1), i / 6.0));
            Border fx = new Border(); fx.Width = W; fx.Height = FAIXA; fx.CornerRadius = new CornerRadius(FAIXA / 2); fx.Background = new LinearGradientBrush(g, 0); f.Children.Add(fx); f.Children.Add(marca); Children.Add(f);
            Arrastar(a, delegate(Point p) { s = p.X / W; v = 1 - p.Y / H; }); Arrastar(f, delegate(Point p) { h = Math.Min(359.9, p.X / W * 360); if (s < .05) s = .7; if (v < .15) v = .8; }); Pintar();
        }
        static Border Bola(double t) { Border b = new Border(); b.Width = b.Height = t; b.CornerRadius = new CornerRadius(t / 2); b.BorderBrush = Brushes.White; b.BorderThickness = new Thickness(3); b.IsHitTestVisible = false; return b; }
        static Border Camada(Brush b) { Border c = new Border(); c.Width = W; c.Height = H; c.CornerRadius = new CornerRadius(12); c.Background = b; c.IsHitTestVisible = false; return c; }
        void Arrastar(Canvas c, Action<Point> por)
        {
            Action<MouseEventArgs> vai = delegate(MouseEventArgs e) { Point p = e.GetPosition(c); p.X = Math.Max(0, Math.Min(W, p.X)); p.Y = Math.Max(0, Math.Min(H, p.Y)); por(p); Pintar(); if (Mudou != null) Mudou(Cor); };
            c.Background = Brushes.Transparent; c.MouseLeftButtonDown += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; c.CaptureMouse(); vai(e); }; c.MouseMove += delegate(object o, MouseEventArgs e) { if (c.IsMouseCaptured) vai(e); };
            c.MouseLeftButtonUp += delegate { c.ReleaseMouseCapture(); };
            c.LostMouseCapture += delegate { ultima = Cor; uh = h; us = s; uv = v; if (Soltou != null) Soltou(ultima); };
        }
        Color Cor { get { return Tema.DeHsv(h, s, v); } }
        void Pintar() { campo.Background = Tema.B(Tema.DeHsv(h, 1, 1)); mira.Background = Tema.B(Cor); marca.Background = campo.Background; Canvas.SetLeft(mira, s * W - 9); Canvas.SetTop(mira, (1 - v) * H - 9); Canvas.SetLeft(marca, h / 360 * W - FAIXA / 2 - 2); Canvas.SetTop(marca, -2); }
    }
}
