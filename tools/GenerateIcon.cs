using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Xml;

// Run from the project root. The artwork is the transparent mark in logo.svg.
class IconGenerator {
    static Bitmap Render(XmlElement svg, int size) {
        Bitmap image = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(image)) {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.ScaleTransform(size / 256f, size / 256f);
            foreach (XmlElement shape in svg.ChildNodes) {
                if (shape.Name == "title") continue;
                using (Brush fill = new SolidBrush(ColorTranslator.FromHtml(shape.GetAttribute("fill")))) {
                    if (shape.Name == "circle") {
                        int r = int.Parse(shape.GetAttribute("r"));
                        g.FillEllipse(fill, int.Parse(shape.GetAttribute("cx")) - r,
                            int.Parse(shape.GetAttribute("cy")) - r, 2 * r, 2 * r);
                        continue;
                    }
                    using (GraphicsPath path = new GraphicsPath()) {
                        if (shape.Name == "polygon") {
                            string[] pairs = shape.GetAttribute("points").Split(' ');
                            Point[] points = Array.ConvertAll(pairs, pair => {
                                string[] xy = pair.Split(',');
                                return new Point(int.Parse(xy[0]), int.Parse(xy[1]));
                            });
                            path.AddPolygon(points);
                        } else if (shape.Name == "path") {
                            // Needle: move, line, two cubic curves, close.
                            string[] tokens = shape.GetAttribute("d").Split(' ');
                            Point[] points = new Point[8];
                            for (int i = 0; i < points.Length; i++)
                                points[i] = new Point(int.Parse(tokens[i*2].TrimStart('M','L','C')),
                                    int.Parse(tokens[i*2+1]));
                            path.AddLine(points[0], points[1]);
                            path.AddBezier(points[1], points[2], points[3], points[4]);
                            path.AddBezier(points[4], points[5], points[6], points[7]);
                            path.CloseFigure();
                        } else throw new InvalidDataException(shape.Name);
                        g.FillPath(fill, path);
                        // Keep the edge visible on light taskbars at small sizes.
                        float minimum = shape.Name == "path" ? 160f : 96f;
                        float width = Math.Max(int.Parse(shape.GetAttribute("stroke-width")), minimum / size);
                        using (Pen outline = new Pen(ColorTranslator.FromHtml(shape.GetAttribute("stroke")), width)) {
                            if (shape.Name == "path") outline.LineJoin = LineJoin.Round;
                            else if (size < 32) outline.LineJoin = LineJoin.Bevel;
                            g.DrawPath(outline, path);
                        }
                    }
                }
            }
        }
        return image;
    }

    static byte[] Encode(Bitmap image) {
        using (MemoryStream data = new MemoryStream())
        using (BinaryWriter writer = new BinaryWriter(data)) {
            int n = image.Width;
            if (n == 256) {
                image.Save(data, ImageFormat.Png);
            } else {
                // Windows 32-bit DIB: bottom-up BGRA followed by a DWORD-aligned AND mask.
                writer.Write(40);
                writer.Write(n);
                writer.Write(n * 2);
                writer.Write((ushort)1);
                writer.Write((ushort)32);
                writer.Write(new byte[24]);
                int stride = ((n + 31) / 32) * 4;
                byte[] mask = new byte[n * stride];
                for (int row = 0; row < n; row++) {
                    for (int x = 0; x < n; x++) {
                        Color pixel = image.GetPixel(x, n - row - 1);
                        writer.Write(pixel.ToArgb());
                        if (pixel.A == 0) mask[row * stride + x / 8] |= (byte)(128 >> (x % 8));
                    }
                }
                writer.Write(mask);
            }
            return data.ToArray();
        }
    }

    public static void Main() {
        XmlDocument svg = new XmlDocument();
        svg.Load("logo.svg");
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 96, 128, 256 };
        byte[][] images = new byte[sizes.Length][];
        Directory.CreateDirectory("previews");
        for (int i = 0; i < sizes.Length; i++) {
            using (Bitmap image = Render(svg.DocumentElement, sizes[i])) {
                image.Save("previews/icon_" + sizes[i] + ".png", ImageFormat.Png);
                images[i] = Encode(image);
            }
        }
        using (BinaryWriter writer = new BinaryWriter(File.Create("app.ico"))) {
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++) {
                writer.Write((byte)(sizes[i] % 256));
                writer.Write((byte)(sizes[i] % 256));
                writer.Write((ushort)0);
                writer.Write((ushort)1);
                writer.Write((ushort)32);
                writer.Write(images[i].Length);
                writer.Write(offset);
                offset += images[i].Length;
            }
            foreach (byte[] image in images) writer.Write(image);
        }
    }
}
