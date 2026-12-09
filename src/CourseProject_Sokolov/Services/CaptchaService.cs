using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Security.Cryptography;
using System.Text;

namespace CourseProject_Sokolov.Services
{
    internal sealed class CaptchaService : IDisposable
    {
        private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        private const int Length = 4;

        private readonly Random _random = new Random();
        private Bitmap _image;

        public string Code { get; private set; }

        public Bitmap Image
        {
            get { return _image; }
        }

        public Bitmap Generate(int width = 210, int height = 70)
        {
            string next;
            do
            {
                next = NextCode();
            } while (next == Code);
            Code = next;

            var bitmap = new Bitmap(width, height);
            using (var g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

                using (var background = new LinearGradientBrush(
                    new Rectangle(0, 0, width, height),
                    Color.FromArgb(253, 246, 234), Color.FromArgb(240, 225, 200), 20f))
                {
                    g.FillRectangle(background, 0, 0, width, height);
                }

                using (var pen = new Pen(Color.FromArgb(70, 198, 124, 42), 1.5f))
                {
                    for (int i = 0; i < 7; i++)
                        g.DrawLine(pen,
                            _random.Next(width), _random.Next(height),
                            _random.Next(width), _random.Next(height));
                }

                float step = (float)width / (Length + 1);
                for (int i = 0; i < Code.Length; i++)
                {
                    var state = g.Save();
                    float x = step * (i + 0.7f);
                    float y = height / 2f + (i % 2 == 0 ? -9 : 9) + _random.Next(-3, 4);

                    g.TranslateTransform(x, y);
                    g.RotateTransform(_random.Next(-24, 25));

                    using (var font = new Font("Segoe UI", _random.Next(24, 30),
                                               FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var brush = new SolidBrush(Color.FromArgb(
                               _random.Next(40, 90), _random.Next(30, 70), _random.Next(30, 70))))
                    {
                        string ch = Code[i].ToString();
                        SizeF size = g.MeasureString(ch, font);
                        g.DrawString(ch, font, brush, -size.Width / 2, -size.Height / 2);
                        using (var strike = new Pen(Color.FromArgb(155, 115, 59, 24), 1.5f))
                            g.DrawLine(strike, -size.Width / 2, 1, size.Width / 2, 1);
                    }
                    g.Restore(state);
                }

                using (var brush = new SolidBrush(Color.FromArgb(90, 120, 90, 60)))
                {
                    for (int i = 0; i < 120; i++)
                        g.FillRectangle(brush, _random.Next(width), _random.Next(height), 2, 2);
                }

                g.DrawRectangle(Pens.Silver, 0, 0, width - 1, height - 1);
            }

            if (_image != null) _image.Dispose();
            _image = bitmap;
            return _image;
        }

        private string NextCode()
        {
            var buffer = new byte[Length];
            using (var rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(buffer);
            }

            var builder = new StringBuilder(Length);
            for (int i = 0; i < Length; i++)
                builder.Append(Alphabet[buffer[i] % Alphabet.Length]);
            return builder.ToString();
        }

        public void Dispose()
        {
            if (_image != null)
            {
                _image.Dispose();
                _image = null;
            }
        }
    }
}
