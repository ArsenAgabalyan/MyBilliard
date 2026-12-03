using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Billiard
{
    public partial class Form1 : Form
    {
        // Модель шара для визуализации
        private class PoolBall
        {
            public int Number { get; set; }
            public Color BaseColor { get; set; }
            public bool IsStriped { get; set; }
            // Координаты в относительных единицах стола: X от 0.0 до 2.0, Y от 0.0 до 1.0
            public float RelX { get; set; }
            public float RelY { get; set; }
        }

        private readonly List<PoolBall> _balls = new List<PoolBall>();
        private const float BallRelRadius = 0.028f; // Радиус шара относительно ширины (высоты) поля

        public Form1()
        {
            InitializeComponent();
            SetupForm();
            InitRack();
        }

        private void SetupForm()
        {
            this.Text = "American Pool — 8-Ball";
            this.ClientSize = new Size(1280, 720);
            this.MinimumSize = new Size(800, 500);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(18, 20, 24);

            // Включаем аппаратное сглаживание и двойную буферизацию без мерцания
            this.SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw, true);
            this.UpdateStyles();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            this.Invalidate();
        }

        /// <summary>
        /// Классическая расстановка пирамиды для американского пула (8-Ball)
        /// </summary>
        private void InitRack()
        {
            _balls.Clear();

            // 1. Биток (белый шар) на линии дома (слева, 25% длины стола)
            _balls.Add(new PoolBall
            {
                Number = 0,
                BaseColor = Color.FromArgb(245, 243, 235),
                IsStriped = false,
                RelX = 0.50f,
                RelY = 0.50f
            });

            // Цвета шаров по стандарту BCA (американский пул)
            var colors = new Dictionary<int, Color>
            {
                { 1, Color.FromArgb(235, 185, 20) },  // Желтый
                { 2, Color.FromArgb(25, 75, 175) },   // Синий
                { 3, Color.FromArgb(215, 40, 35) },   // Красный
                { 4, Color.FromArgb(85, 35, 135) },   // Фиолетовый
                { 5, Color.FromArgb(235, 105, 25) },  // Оранжевый
                { 6, Color.FromArgb(25, 125, 65) },   // Зеленый
                { 7, Color.FromArgb(135, 30, 40) },   // Бордовый
                { 8, Color.FromArgb(25, 25, 28) }     // Черный (Восьмерка)
            };

            // Порядок шаров в треугольнике (8-ка в центре, в углах разные типы)
            int[] rackOrder = { 1, 9, 2, 10, 8, 3, 11, 7, 14, 4, 5, 13, 15, 6, 12 };

            float startX = 1.48f; // Точка пирамиды (справа)
            float startY = 0.50f;
            float r = BallRelRadius;
            float dx = r * 1.75f; // Смещение между рядами по X
            float dy = r * 2.03f; // Смещение между шарами по Y (с микрозазором)

            int index = 0;
            for (int row = 0; row < 5; row++)
            {
                float currentX = startX + row * dx;
                float currentY = startY - (row * dy) / 2f;

                for (int col = 0; col <= row; col++)
                {
                    int num = rackOrder[index++];
                    int colorKey = num > 8 ? num - 8 : num;

                    _balls.Add(new PoolBall
                    {
                        Number = num,
                        BaseColor = colors[colorKey],
                        IsStriped = num > 8,
                        RelX = currentX,
                        RelY = currentY + col * dy
                    });
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;

            // Максимальное качество рендера
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            // 1. Расчет геометрии стола с сохранением пропорций 2:1
            float margin = Math.Min(ClientSize.Width, ClientSize.Height) * 0.11f;
            float availW = ClientSize.Width - margin * 2;
            float availH = ClientSize.Height - margin * 2;

            float feltW, feltH;
            if (availW / availH > 2.0f)
            {
                feltH = availH;
                feltW = feltH * 2.0f;
            }
            else
            {
                feltW = availW;
                feltH = feltW / 2.0f;
            }

            float feltX = (ClientSize.Width - feltW) / 2f;
            float feltY = (ClientSize.Height - feltH) / 2f;
            RectangleF feltRect = new RectangleF(feltX, feltY, feltW, feltH);

            float borderThickness = feltH * 0.115f;
            RectangleF tableOuterRect = new RectangleF(
                feltX - borderThickness,
                feltY - borderThickness,
                feltW + borderThickness * 2,
                feltH + borderThickness * 2);

            // 2. Отрисовка атмосферы комнаты и света над столом
            DrawRoomAtmosphere(g, tableOuterRect);

            // 3. Отрисовка деревянного корпуса и металлических уголков
            DrawTableFrame(g, tableOuterRect, feltRect, borderThickness);

            // 4. Отрисовка сукна, разметки и светового пятна от лампы
            DrawFeltAndMarkings(g, feltRect);

            // 5. Отрисовка 6 луз
            DrawPockets(g, feltRect, borderThickness);

            // 6. Отрисовка всех шаров с реалистичными тенями и бликами
            DrawBalls(g, feltRect);
        }

        private void DrawRoomAtmosphere(Graphics g, RectangleF tableOuter)
        {
            // Темный фон комнаты
            g.Clear(Color.FromArgb(16, 18, 22));

            // Мягкое рассеянное свечение от бильярдного светильника на пол вокруг стола
            using (GraphicsPath path = new GraphicsPath())
            {
                RectangleF glowRect = RectangleF.Inflate(tableOuter, tableOuter.Width * 0.25f, tableOuter.Height * 0.35f);
                path.AddEllipse(glowRect);

                using (PathGradientBrush pgb = new PathGradientBrush(path))
                {
                    pgb.CenterColor = Color.FromArgb(45, 35, 65, 55);
                    pgb.SurroundColors = new[] { Color.FromArgb(0, 16, 18, 22) };
                    g.FillPath(pgb, path);
                }
            }

            // Глубокая тень под самим столом
            RectangleF shadowRect = new RectangleF(
                tableOuter.X + 12,
                tableOuter.Y + 18,
                tableOuter.Width,
                tableOuter.Height);

            using (GraphicsPath shadowPath = CreateRoundedRect(shadowRect, 26f))
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(160, 0, 0, 0)))
            {
                g.FillPath(shadowBrush, shadowPath);
            }
        }

        private void DrawTableFrame(Graphics g, RectangleF outer, RectangleF felt, float border)
        {
            float cornerRadius = border * 0.65f;

            // Основной деревянный массив (благородный темный орех / махагон)
            using (GraphicsPath framePath = CreateRoundedRect(outer, cornerRadius))
            using (LinearGradientBrush woodBrush = new LinearGradientBrush(
                outer,
                Color.FromArgb(88, 46, 28),
                Color.FromArgb(46, 22, 13),
                LinearGradientMode.ForwardDiagonal))
            {
                g.FillPath(woodBrush, framePath);

                // Тонкая полированная фаска по внешнему краю
                using (Pen rimPen = new Pen(Color.FromArgb(120, 160, 95, 60), 2f))
                {
                    g.DrawPath(rimPen, framePath);
                }
            }

            // Латунные / металлические накладки на 4 углах стола
            float capSize = border * 1.15f;
            DrawCornerCap(g, outer.Left, outer.Top, capSize, 0);
            DrawCornerCap(g, outer.Right - capSize, outer.Top, capSize, 1);
            DrawCornerCap(g, outer.Right - capSize, outer.Bottom - capSize, capSize, 2);
            DrawCornerCap(g, outer.Left, outer.Bottom - capSize, capSize, 3);

            // "Бриллианты" (прицельные маркеры на бортах — стандарт пула)
            using (SolidBrush diamondBrush = new SolidBrush(Color.FromArgb(215, 205, 175)))
            {
                float dSize = border * 0.11f;
                // Верхний и нижний борта (по 3 точки на каждую половину)
                for (int i = 1; i <= 7; i++)
                {
                    if (i == 4) continue; // На месте средней лузы маркера нет
                    float x = felt.Left + (felt.Width / 8f) * i;
                    DrawDiamond(g, diamondBrush, x, felt.Top - border * 0.5f, dSize);
                    DrawDiamond(g, diamondBrush, x, felt.Bottom + border * 0.5f, dSize);
                }
                // Левый и правый короткие борта (по 3 точки)
                for (int i = 1; i <= 3; i++)
                {
                    float y = felt.Top + (felt.Height / 4f) * i;
                    DrawDiamond(g, diamondBrush, felt.Left - border * 0.5f, y, dSize);
                    DrawDiamond(g, diamondBrush, felt.Right + border * 0.5f, y, dSize);
                }
            }
        }

        private void DrawCornerCap(Graphics g, float x, float y, float size, int cornerIndex)
        {
            RectangleF rect = new RectangleF(x, y, size, size);
            using (LinearGradientBrush metalBrush = new LinearGradientBrush(
                rect,
                Color.FromArgb(195, 165, 105),
                Color.FromArgb(95, 75, 40),
                LinearGradientMode.ForwardDiagonal))
            using (GraphicsPath path = CreateRoundedRect(rect, size * 0.35f))
            {
                g.FillPath(metalBrush, path);
            }
        }

        private void DrawDiamond(Graphics g, Brush brush, float cx, float cy, float r)
        {
            PointF[] pts =
            {
                new PointF(cx, cy - r),
                new PointF(cx + r * 0.7f, cy),
                new PointF(cx, cy + r),
                new PointF(cx - r * 0.7f, cy)
            };
            g.FillPolygon(brush, pts);
        }

        private void DrawFeltAndMarkings(Graphics g, RectangleF felt)
        {
            // Базовый цвет турнирного сукна (глубокий изумрудный)
            using (SolidBrush baseFelt = new SolidBrush(Color.FromArgb(22, 108, 72)))
            {
                g.FillRectangle(baseFelt, felt);
            }

            // Эффект направленного светильника над центром стола (световой конус)
            using (GraphicsPath lightPath = new GraphicsPath())
            {
                lightPath.AddEllipse(RectangleF.Inflate(felt, felt.Width * 0.1f, felt.Height * 0.15f));
                using (PathGradientBrush lightBrush = new PathGradientBrush(lightPath))
                {
                    lightBrush.CenterColor = Color.FromArgb(85, 65, 195, 135);
                    lightBrush.SurroundColors = new[] { Color.FromArgb(0, 15, 75, 50) };
                    g.FillRectangle(lightBrush, felt);
                }
            }

            // Внутренняя тень от деревянных бортов на сукне (создает глубину)
            float shadowDepth = felt.Height * 0.032f;
            DrawInnerEdgeShadow(g, new RectangleF(felt.Left, felt.Top, felt.Width, shadowDepth), LinearGradientMode.Vertical, true);
            DrawInnerEdgeShadow(g, new RectangleF(felt.Left, felt.Bottom - shadowDepth, felt.Width, shadowDepth), LinearGradientMode.Vertical, false);
            DrawInnerEdgeShadow(g, new RectangleF(felt.Left, felt.Top, shadowDepth, felt.Height), LinearGradientMode.Horizontal, true);
            DrawInnerEdgeShadow(g, new RectangleF(felt.Right - shadowDepth, felt.Top, shadowDepth, felt.Height), LinearGradientMode.Horizontal, false);

            // Тонкая окантовка отбойников (резины бортов)
            using (Pen cushionPen = new Pen(Color.FromArgb(140, 12, 55, 36), 2.5f))
            {
                g.DrawRectangle(cushionPen, felt.X, felt.Y, felt.Width, felt.Height);
            }

            // Турнирная разметка сукна: Линия дома (Head String) и Точка пирамиды (Foot Spot)
            using (Pen linePen = new Pen(Color.FromArgb(65, 220, 245, 235), 1.5f))
            {
                float headLineX = felt.Left + felt.Width * 0.25f;
                g.DrawLine(linePen, headLineX, felt.Top + 4, headLineX, felt.Bottom - 4);
            }

            using (SolidBrush spotBrush = new SolidBrush(Color.FromArgb(90, 220, 245, 235)))
            {
                float spotR = 3.5f;
                // Точка дома (слева)
                float headSpotX = felt.Left + felt.Width * 0.25f;
                float centerY = felt.Top + felt.Height * 0.5f;
                g.FillEllipse(spotBrush, headSpotX - spotR, centerY - spotR, spotR * 2, spotR * 2);

                // Точка пирамиды (справа)
                float footSpotX = felt.Left + felt.Width * 0.74f;
                g.FillEllipse(spotBrush, footSpotX - spotR, centerY - spotR, spotR * 2, spotR * 2);
            }
        }

        private void DrawInnerEdgeShadow(Graphics g, RectangleF rect, LinearGradientMode mode, bool darkFirst)
        {
            Color c1 = Color.FromArgb(115, 5, 25, 16);
            Color c2 = Color.FromArgb(0, 5, 25, 16);
            using (LinearGradientBrush brush = new LinearGradientBrush(rect, darkFirst ? c1 : c2, darkFirst ? c2 : c1, mode))
            {
                g.FillRectangle(brush, rect);
            }
        }

        private void DrawPockets(Graphics g, RectangleF felt, float border)
        {
            float cornerPocketR = felt.Height * 0.052f;
            float sidePocketR = felt.Height * 0.048f;

            // 4 угловые лузы (слегка утоплены в угол)
            float cornerOffset = cornerPocketR * 0.22f;
            PointF[] corners =
            {
                new PointF(felt.Left + cornerOffset, felt.Top + cornerOffset),
                new PointF(felt.Right - cornerOffset, felt.Top + cornerOffset),
                new PointF(felt.Right - cornerOffset, felt.Bottom - cornerOffset),
                new PointF(felt.Left + cornerOffset, felt.Bottom - cornerOffset)
            };

            foreach (var pt in corners)
            {
                DrawSinglePocket(g, pt, cornerPocketR);
            }

            // 2 средние лузы
            float sideOffset = sidePocketR * 0.35f;
            DrawSinglePocket(g, new PointF(felt.Left + felt.Width / 2f, felt.Top - sideOffset), sidePocketR);
            DrawSinglePocket(g, new PointF(felt.Left + felt.Width / 2f, felt.Bottom + sideOffset), sidePocketR);
        }

        private void DrawSinglePocket(Graphics g, PointF center, float radius)
        {
            // Кожаный ободок лузы
            RectangleF rimRect = new RectangleF(center.X - radius * 1.18f, center.Y - radius * 1.18f, radius * 2.36f, radius * 2.36f);
            using (SolidBrush leatherBrush = new SolidBrush(Color.FromArgb(35, 20, 14)))
            {
                g.FillEllipse(leatherBrush, rimRect);
            }

            // Черная глубина лузы
            RectangleF holeRect = new RectangleF(center.X - radius, center.Y - radius, radius * 2, radius * 2);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(holeRect);
                using (PathGradientBrush holeBrush = new PathGradientBrush(path))
                {
                    holeBrush.CenterColor = Color.FromArgb(8, 9, 11);
                    holeBrush.SurroundColors = new[] { Color.FromArgb(24, 26, 30) };
                    g.FillEllipse(holeBrush, holeRect);
                }
            }
        }

        private void DrawBalls(Graphics g, RectangleF felt)
        {
            float ballRadius = felt.Height * BallRelRadius;
            float tableCenterX = felt.Left + felt.Width / 2f;
            float tableCenterY = felt.Top + felt.Height / 2f;

            // Сначала рисуем тени всех шаров, чтобы они не перекрывали соседние шары
            foreach (var ball in _balls)
            {
                float bx = felt.Left + ball.RelX * felt.Height;
                float by = felt.Top + ball.RelY * felt.Height;

                // Смещение тени зависит от положения шара относительно центральной лампы
                float shadowOffsetX = (bx - tableCenterX) * 0.025f + ballRadius * 0.18f;
                float shadowOffsetY = (by - tableCenterY) * 0.025f + ballRadius * 0.22f;

                RectangleF shadowRect = new RectangleF(
                    bx - ballRadius + shadowOffsetX,
                    by - ballRadius + shadowOffsetY,
                    ballRadius * 2f,
                    ballRadius * 2f);

                using (GraphicsPath sPath = new GraphicsPath())
                {
                    sPath.AddEllipse(shadowRect);
                    using (PathGradientBrush sBrush = new PathGradientBrush(sPath))
                    {
                        sBrush.CenterColor = Color.FromArgb(145, 5, 20, 12);
                        sBrush.SurroundColors = new[] { Color.FromArgb(0, 5, 20, 12) };
                        g.FillEllipse(sBrush, shadowRect);
                    }
                }
            }

            // Теперь рисуем сами шары
            using (Font numFont = new Font("Segoe UI", Math.Max(6f, ballRadius * 0.62f), FontStyle.Bold))
            using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                foreach (var ball in _balls)
                {
                    float bx = felt.Left + ball.RelX * felt.Height;
                    float by = felt.Top + ball.RelY * felt.Height;
                    RectangleF ballRect = new RectangleF(bx - ballRadius, by - ballRadius, ballRadius * 2f, ballRadius * 2f);

                    GraphicsState state = g.Save();
                    using (GraphicsPath clipPath = new GraphicsPath())
                    {
                        clipPath.AddEllipse(ballRect);
                        g.SetClip(clipPath);

                        // 1. Основной цвет (для полосатых — слоновая кость, для сплошных — цвет шара)
                        Color mainFill = ball.IsStriped ? Color.FromArgb(245, 243, 235) : ball.BaseColor;
                        using (SolidBrush baseBrush = new SolidBrush(mainFill))
                        {
                            g.FillEllipse(baseBrush, ballRect);
                        }

                        // 2. Цветная полоса для шаров 9-15
                        if (ball.IsStriped)
                        {
                            float stripeH = ballRadius * 1.15f;
                            RectangleF stripeRect = new RectangleF(
                                ballRect.Left,
                                by - stripeH / 2f,
                                ballRect.Width,
                                stripeH);

                            using (SolidBrush stripeBrush = new SolidBrush(ball.BaseColor))
                            {
                                g.FillRectangle(stripeBrush, stripeRect);
                            }
                        }

                        // 3. Объемное затенение сферы (3D-эффект)
                        using (GraphicsPath shadePath = new GraphicsPath())
                        {
                            shadePath.AddEllipse(RectangleF.Inflate(ballRect, ballRadius * 0.25f, ballRadius * 0.25f));
                            using (PathGradientBrush shadeBrush = new PathGradientBrush(shadePath))
                            {
                                shadeBrush.CenterPoint = new PointF(bx - ballRadius * 0.3f, by - ballRadius * 0.3f);
                                shadeBrush.CenterColor = Color.FromArgb(0, 0, 0, 0);
                                shadeBrush.SurroundColors = new[] { Color.FromArgb(145, 0, 0, 0) };
                                g.FillEllipse(shadeBrush, ballRect);
                            }
                        }

                        // 4. Белый кружок и номер (для всех шаров, кроме битка)
                        if (ball.Number > 0)
                        {
                            float numCircleR = ballRadius * 0.44f;
                            RectangleF numRect = new RectangleF(
                                bx - numCircleR,
                                by - numCircleR,
                                numCircleR * 2f,
                                numCircleR * 2f);

                            using (SolidBrush whiteCircle = new SolidBrush(Color.FromArgb(248, 248, 245)))
                            {
                                g.FillEllipse(whiteCircle, numRect);
                            }

                            using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(20, 20, 22)))
                            {
                                g.DrawString(ball.Number.ToString(), numFont, textBrush, numRect, sf);
                            }
                        }

                        // 5. Глянцевый блик сверху (отражение лампы на лакированной поверхности шара)
                        float glSpecW = ballRadius * 0.55f;
                        float glSpecH = ballRadius * 0.32f;
                        RectangleF glareRect = new RectangleF(
                            bx - ballRadius * 0.45f,
                            by - ballRadius * 0.65f,
                            glSpecW,
                            glSpecH);

                        using (LinearGradientBrush glareBrush = new LinearGradientBrush(
                            glareRect,
                            Color.FromArgb(190, 255, 255, 255),
                            Color.FromArgb(0, 255, 255, 255),
                            LinearGradientMode.Vertical))
                        {
                            g.FillEllipse(glareBrush, glareRect);
                        }
                    }
                    g.Restore(state);

                    // Тончайший контур шара для четкости на стыках в пирамиде
                    using (Pen outlinePen = new Pen(Color.FromArgb(60, 0, 0, 0), 1f))
                    {
                        g.DrawEllipse(outlinePen, ballRect);
                    }
                }
            }
        }

        private GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
        {
            float diameter = radius * 2f;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}