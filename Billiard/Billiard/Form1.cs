using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Billiard
{
    public partial class Form1 : Form
    {
        private enum BallGroup
        {
            None,
            Solids,
            Stripes
        }

        private class Ball
        {
            public int Number;
            public float X;
            public float Y;
            public float Vx;
            public float Vy;
            public float Radius;
            public Color Color;
            public bool IsStriped;
            public bool IsCue;
            public bool IsEight;
            public bool Pocketed;
            public int PocketOrder;
        }

        private readonly List<Ball> balls = new List<Ball>();
        private readonly List<PointF> pockets = new List<PointF>();
        private readonly Timer gameTimer = new Timer();

        private RectangleF tableOuter;
        private RectangleF tableFelt;
        private RectangleF ballTrackRect;
        private float pocketRadius = 23f;
        private float ballRadius = 13.5f;

        private PointF mousePos;
        private float aimAngle = 0f;
        private bool isPullingCue = false;
        private PointF pullStartPos;
        private float pullPower = 0f;
        private const float MaxPullBackPixels = 180f;
        private const float MaxShotSpeed = 26f;

        private int currentPlayer = 1;
        private BallGroup player1Group = BallGroup.None;
        private BallGroup player2Group = BallGroup.None;
        private bool ballsMoving = false;
        private bool ballInHand = false;
        private bool validPotThisTurn = false;
        private bool foulThisTurn = false;
        private bool gameOver = false;
        private int pocketCounter = 0;
        private string bannerTitle = "";
        private string bannerSubtitle = "";

        private Rectangle menuBtnRect = new Rectangle(24, 18, 44, 40);
        private Rectangle restartBtnRect = new Rectangle(1020, 18, 114, 40);

        public Form1()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            this.BackColor = Color.FromArgb(14, 21, 33);
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            SetupTable();
            ResetGame();

            gameTimer.Interval = 16;
            gameTimer.Tick += GameLoop;
            gameTimer.Start();

            this.MouseDown += OnMouseDown;
            this.MouseMove += OnMouseMove;
            this.MouseUp += OnMouseUp;
            this.MouseWheel += OnMouseWheel;
            this.Paint += OnPaint;
        }

        private void SetupTable()
        {
            tableOuter = new RectangleF(85, 96, 945, 535);
            float cushion = 38f;
            tableFelt = new RectangleF(
                tableOuter.X + cushion,
                tableOuter.Y + cushion,
                tableOuter.Width - cushion * 2,
                tableOuter.Height - cushion * 2
            );

            ballTrackRect = new RectangleF(1055, 165, 42, 466);

            pockets.Clear();
            pockets.Add(new PointF(tableFelt.Left + 3, tableFelt.Top + 3));
            pockets.Add(new PointF(tableFelt.Left + tableFelt.Width / 2f, tableFelt.Top - 5));
            pockets.Add(new PointF(tableFelt.Right - 3, tableFelt.Top + 3));
            pockets.Add(new PointF(tableFelt.Left + 3, tableFelt.Bottom - 3));
            pockets.Add(new PointF(tableFelt.Left + tableFelt.Width / 2f, tableFelt.Bottom + 5));
            pockets.Add(new PointF(tableFelt.Right - 3, tableFelt.Bottom - 3));
        }

        private void ResetGame()
        {
            balls.Clear();
            currentPlayer = 1;
            player1Group = BallGroup.None;
            player2Group = BallGroup.None;
            ballsMoving = false;
            ballInHand = false;
            validPotThisTurn = false;
            foulThisTurn = false;
            gameOver = false;
            isPullingCue = false;
            pullPower = 0f;
            pocketCounter = 0;
            bannerTitle = "";
            bannerSubtitle = "";

            float cueX = tableFelt.Left + tableFelt.Width * 0.25f;
            float cueY = tableFelt.Top + tableFelt.Height * 0.5f;

            balls.Add(new Ball
            {
                Number = 0,
                X = cueX,
                Y = cueY,
                Radius = ballRadius,
                Color = Color.FromArgb(248, 248, 245),
                IsCue = true
            });

            Color[] palette =
            {
                Color.FromArgb(245, 192, 24),
                Color.FromArgb(26, 98, 218),
                Color.FromArgb(224, 42, 42),
                Color.FromArgb(124, 44, 184),
                Color.FromArgb(242, 108, 22),
                Color.FromArgb(24, 152, 72),
                Color.FromArgb(148, 28, 42)
            };

            List<int> rackNumbers = new List<int> { 1, 9, 2, 10, 8, 3, 11, 4, 12, 5, 13, 6, 14, 7, 15 };
            float startX = tableFelt.Left + tableFelt.Width * 0.72f;
            float startY = tableFelt.Top + tableFelt.Height * 0.5f;
            float spacingX = ballRadius * 1.76f;
            float spacingY = ballRadius * 2.04f;

            int idx = 0;
            for (int col = 0; col < 5; col++)
            {
                float colX = startX + col * spacingX;
                float colStartY = startY - (col * spacingY) / 2f;

                for (int row = 0; row <= col; row++)
                {
                    int num = rackNumbers[idx++];
                    bool isEight = num == 8;
                    bool isStriped = num > 8;
                    Color c = isEight ? Color.FromArgb(24, 26, 30) : palette[(num - 1) % 7];

                    balls.Add(new Ball
                    {
                        Number = num,
                        X = colX,
                        Y = colStartY + row * spacingY,
                        Radius = ballRadius,
                        Color = c,
                        IsStriped = isStriped,
                        IsEight = isEight
                    });
                }
            }

            Invalidate();
        }

        private void GameLoop(object sender, EventArgs e)
        {
            if (gameOver) return;

            if (ballsMoving)
            {
                int subSteps = 6;
                float dt = 1f / subSteps;

                for (int step = 0; step < subSteps; step++)
                {
                    MoveBalls(dt);
                    ResolveWallCollisions();
                    ResolveBallCollisions();
                    CheckPockets();
                }

                ApplyFriction();

                bool anyMoving = balls.Any(b => !b.Pocketed && (Math.Abs(b.Vx) > 0.01f || Math.Abs(b.Vy) > 0.01f));
                if (!anyMoving)
                {
                    ballsMoving = false;
                    EndTurn();
                }

                Invalidate();
            }
        }

        private void MoveBalls(float dt)
        {
            foreach (var b in balls)
            {
                if (b.Pocketed) continue;
                b.X += b.Vx * dt;
                b.Y += b.Vy * dt;
            }
        }

        private void ApplyFriction()
        {
            float friction = 0.986f;
            foreach (var b in balls)
            {
                if (b.Pocketed) continue;
                b.Vx *= friction;
                b.Vy *= friction;

                if (Math.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy) < 0.06f)
                {
                    b.Vx = 0;
                    b.Vy = 0;
                }
            }
        }

        private void ResolveWallCollisions()
        {
            float restitution = 0.85f;
            foreach (var b in balls)
            {
                if (b.Pocketed) continue;

                if (b.X - b.Radius < tableFelt.Left)
                {
                    b.X = tableFelt.Left + b.Radius;
                    b.Vx = -b.Vx * restitution;
                }
                else if (b.X + b.Radius > tableFelt.Right)
                {
                    b.X = tableFelt.Right - b.Radius;
                    b.Vx = -b.Vx * restitution;
                }

                if (b.Y - b.Radius < tableFelt.Top)
                {
                    b.Y = tableFelt.Top + b.Radius;
                    b.Vy = -b.Vy * restitution;
                }
                else if (b.Y + b.Radius > tableFelt.Bottom)
                {
                    b.Y = tableFelt.Bottom - b.Radius;
                    b.Vy = -b.Vy * restitution;
                }
            }
        }

        private void ResolveBallCollisions()
        {
            float restitution = 0.95f;
            for (int i = 0; i < balls.Count; i++)
            {
                if (balls[i].Pocketed) continue;
                for (int j = i + 1; j < balls.Count; j++)
                {
                    if (balls[j].Pocketed) continue;

                    Ball b1 = balls[i];
                    Ball b2 = balls[j];

                    float dx = b2.X - b1.X;
                    float dy = b2.Y - b1.Y;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                    float minDist = b1.Radius + b2.Radius;

                    if (dist < minDist && dist > 0.0001f)
                    {
                        float nx = dx / dist;
                        float ny = dy / dist;

                        float overlap = (minDist - dist) * 0.5f;
                        b1.X -= nx * overlap;
                        b1.Y -= ny * overlap;
                        b2.X += nx * overlap;
                        b2.Y += ny * overlap;

                        float rvx = b2.Vx - b1.Vx;
                        float rvy = b2.Vy - b1.Vy;
                        float velAlongNormal = rvx * nx + rvy * ny;

                        if (velAlongNormal < 0)
                        {
                            float impulse = -(1f + restitution) * velAlongNormal * 0.5f;
                            float impulseX = impulse * nx;
                            float impulseY = impulse * ny;

                            b1.Vx -= impulseX;
                            b1.Vy -= impulseY;
                            b2.Vx += impulseX;
                            b2.Vy += impulseY;
                        }
                    }
                }
            }
        }

        private void CheckPockets()
        {
            foreach (var b in balls)
            {
                if (b.Pocketed) continue;

                foreach (var p in pockets)
                {
                    float dx = b.X - p.X;
                    float dy = b.Y - p.Y;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);

                    if (dist < pocketRadius)
                    {
                        b.Pocketed = true;
                        b.PocketOrder = ++pocketCounter;
                        b.Vx = 0;
                        b.Vy = 0;

                        if (b.IsCue)
                        {
                            foulThisTurn = true;
                        }
                        else if (b.IsEight)
                        {
                            gameOver = true;
                            BallGroup activeGroup = currentPlayer == 1 ? player1Group : player2Group;
                            int remainingGroupBalls = activeGroup == BallGroup.None
                                ? 7
                                : balls.Count(x => !x.Pocketed && !x.IsCue && !x.IsEight &&
                                    ((activeGroup == BallGroup.Solids && !x.IsStriped) || (activeGroup == BallGroup.Stripes && x.IsStriped)));

                            if (remainingGroupBalls == 0 && !foulThisTurn)
                            {
                                bannerTitle = $"PLAYER {currentPlayer} WINS!";
                                bannerSubtitle = "8-Ball pocketed legally";
                            }
                            else
                            {
                                int winner = currentPlayer == 1 ? 2 : 1;
                                bannerTitle = $"PLAYER {winner} WINS!";
                                bannerSubtitle = foulThisTurn ? "Scratch on 8-Ball" : "Early 8-Ball pocketed";
                            }
                        }
                        else
                        {
                            if (player1Group == BallGroup.None)
                            {
                                if (currentPlayer == 1)
                                {
                                    player1Group = b.IsStriped ? BallGroup.Stripes : BallGroup.Solids;
                                    player2Group = b.IsStriped ? BallGroup.Solids : BallGroup.Stripes;
                                }
                                else
                                {
                                    player2Group = b.IsStriped ? BallGroup.Stripes : BallGroup.Solids;
                                    player1Group = b.IsStriped ? BallGroup.Solids : BallGroup.Stripes;
                                }
                                validPotThisTurn = true;
                            }
                            else
                            {
                                BallGroup currentGroup = currentPlayer == 1 ? player1Group : player2Group;
                                bool isOwnBall = (currentGroup == BallGroup.Solids && !b.IsStriped) ||
                                                 (currentGroup == BallGroup.Stripes && b.IsStriped);
                                if (isOwnBall)
                                    validPotThisTurn = true;
                            }
                        }
                        break;
                    }
                }
            }
        }

        private void EndTurn()
        {
            if (gameOver) return;

            if (foulThisTurn)
            {
                Ball cue = balls.First(b => b.IsCue);
                cue.Pocketed = false;
                cue.Vx = 0;
                cue.Vy = 0;
                PlaceCueBallDefault(cue);
                ballInHand = true;
                currentPlayer = currentPlayer == 1 ? 2 : 1;
            }
            else if (!validPotThisTurn)
            {
                currentPlayer = currentPlayer == 1 ? 2 : 1;
            }

            validPotThisTurn = false;
            foulThisTurn = false;
            UpdateAimAngle();
        }

        private void PlaceCueBallDefault(Ball cue)
        {
            float baseX = tableFelt.Left + tableFelt.Width * 0.25f;
            float baseY = tableFelt.Top + tableFelt.Height * 0.5f;

            for (float offsetY = 0; offsetY < 160; offsetY += 15)
            {
                foreach (float sign in new[] { 1f, -1f })
                {
                    float testY = baseY + offsetY * sign;
                    if (IsValidCuePosition(baseX, testY, cue.Radius))
                    {
                        cue.X = baseX;
                        cue.Y = testY;
                        return;
                    }
                }
            }

            cue.X = baseX;
            cue.Y = baseY;
        }

        private bool IsValidCuePosition(float x, float y, float r)
        {
            if (x < tableFelt.Left + r || x > tableFelt.Right - r ||
                y < tableFelt.Top + r || y > tableFelt.Bottom - r)
                return false;

            return !balls.Any(b => !b.IsCue && !b.Pocketed &&
                Math.Sqrt(Math.Pow(b.X - x, 2) + Math.Pow(b.Y - y, 2)) < r + b.Radius + 1f);
        }

        private void UpdateAimAngle()
        {
            Ball cue = balls.First(b => b.IsCue);
            if (cue.Pocketed) return;
            float dx = mousePos.X - cue.X;
            float dy = mousePos.Y - cue.Y;
            if (Math.Abs(dx) > 0.1f || Math.Abs(dy) > 0.1f)
            {
                aimAngle = (float)Math.Atan2(dy, dx);
            }
        }

        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && isPullingCue)
            {
                isPullingCue = false;
                pullPower = 0f;
                UpdateAimAngle();
                Invalidate();
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            if (restartBtnRect.Contains(e.Location) || menuBtnRect.Contains(e.Location))
            {
                ResetGame();
                return;
            }

            if (ballsMoving || gameOver) return;

            if (ballInHand)
            {
                Ball cue = balls.First(b => b.IsCue);
                if (IsValidCuePosition(cue.X, cue.Y, cue.Radius))
                {
                    ballInHand = false;
                    UpdateAimAngle();
                    Invalidate();
                }
                return;
            }

            isPullingCue = true;
            pullStartPos = e.Location;
            pullPower = 0f;
            Invalidate();
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            mousePos = e.Location;

            if (ballInHand && !ballsMoving && !gameOver)
            {
                Ball cue = balls.First(b => b.IsCue);
                float clampedX = Math.Max(tableFelt.Left + cue.Radius, Math.Min(tableFelt.Right - cue.Radius, e.X));
                float clampedY = Math.Max(tableFelt.Top + cue.Radius, Math.Min(tableFelt.Bottom - cue.Radius, e.Y));
                if (IsValidCuePosition(clampedX, clampedY, cue.Radius))
                {
                    cue.X = clampedX;
                    cue.Y = clampedY;
                }
                Invalidate();
                return;
            }

            if (ballsMoving || gameOver) return;

            if (isPullingCue)
            {
                float backDirX = -(float)Math.Cos(aimAngle);
                float backDirY = -(float)Math.Sin(aimAngle);

                float dragX = e.X - pullStartPos.X;
                float dragY = e.Y - pullStartPos.Y;

                float pullProjection = dragX * backDirX + dragY * backDirY;
                float clampedPull = Math.Max(0f, Math.Min(MaxPullBackPixels, pullProjection));
                pullPower = clampedPull / MaxPullBackPixels;
                Invalidate();
            }
            else
            {
                UpdateAimAngle();
                Invalidate();
            }
        }

        private void OnMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || !isPullingCue) return;

            isPullingCue = false;

            if (pullPower > 0.04f)
            {
                float speed = pullPower * MaxShotSpeed;
                Ball cue = balls.First(b => b.IsCue);

                cue.Vx = (float)Math.Cos(aimAngle) * speed;
                cue.Vy = (float)Math.Sin(aimAngle) * speed;

                ballsMoving = true;
                validPotThisTurn = false;
                foulThisTurn = false;
            }

            pullPower = 0f;
            Invalidate();
        }

        private void OnMouseWheel(object sender, MouseEventArgs e)
        {
            if (ballsMoving || gameOver || ballInHand || isPullingCue) return;
            aimAngle += e.Delta > 0 ? -0.012f : 0.012f;
            Invalidate();
        }

        private void OnPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            DrawBackground(g);
            DrawTopHUD(g);
            DrawBallReturnTrack(g);
            DrawTable(g);
            DrawBalls(g);

            if (!ballsMoving && !gameOver)
            {
                if (ballInHand)
                    DrawBallInHandRing(g);
                else
                    DrawAimingSystem(g);
            }

            if (gameOver)
            {
                DrawGameOverBanner(g);
            }
        }

        private void DrawBackground(Graphics g)
        {
            using (LinearGradientBrush bg = new LinearGradientBrush(
                this.ClientRectangle,
                Color.FromArgb(18, 28, 46),
                Color.FromArgb(10, 16, 28),
                LinearGradientMode.Vertical))
            {
                g.FillRectangle(bg, this.ClientRectangle);
            }
        }

        private void DrawTopHUD(Graphics g)
        {
            using (SolidBrush topShade = new SolidBrush(Color.FromArgb(200, 12, 18, 30)))
                g.FillRectangle(topShade, 0, 0, this.ClientSize.Width, 78);

            using (GraphicsPath menuPath = CreateRoundedRect(menuBtnRect, 8))
            using (LinearGradientBrush menuBg = new LinearGradientBrush(menuBtnRect, Color.FromArgb(62, 198, 78), Color.FromArgb(34, 142, 46), LinearGradientMode.Vertical))
            using (Pen menuBorder = new Pen(Color.FromArgb(145, 245, 155), 1.5f))
            {
                g.FillPath(menuBg, menuPath);
                g.DrawPath(menuBorder, menuPath);
                for (int i = 0; i < 3; i++)
                {
                    float ly = menuBtnRect.Y + 12 + i * 7;
                    using (Pen linePen = new Pen(Color.White, 2.5f))
                    {
                        linePen.StartCap = LineCap.Round;
                        linePen.EndCap = LineCap.Round;
                        g.DrawLine(linePen, menuBtnRect.X + 12, ly, menuBtnRect.Right - 12, ly);
                    }
                }
            }

            DrawPlayerHUDBlock(g, 1, 88, true, currentPlayer == 1 && !gameOver, player1Group);
            DrawPlayerHUDBlock(g, 2, 610, false, currentPlayer == 2 && !gameOver, player2Group);

            Rectangle centerBox = new Rectangle(514, 12, 86, 54);
            using (GraphicsPath cPath = CreateRoundedRect(centerBox, 10))
            using (SolidBrush cBg = new SolidBrush(Color.FromArgb(24, 34, 52)))
            using (Pen cBorder = new Pen(Color.FromArgb(72, 92, 124), 1.5f))
            using (Font modeFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (Font subFont = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            {
                g.FillPath(cBg, cPath);
                g.DrawPath(cBorder, cPath);
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("8-BALL", modeFont, Brushes.Gold, new RectangleF(centerBox.X, centerBox.Y + 6, centerBox.Width, 22), sf);
                g.DrawString("2 PLAYERS", subFont, Brushes.LightSteelBlue, new RectangleF(centerBox.X, centerBox.Y + 27, centerBox.Width, 20), sf);
            }

            using (GraphicsPath resPath = CreateRoundedRect(restartBtnRect, 8))
            using (LinearGradientBrush resBg = new LinearGradientBrush(restartBtnRect, Color.FromArgb(44, 124, 212), Color.FromArgb(26, 82, 152), LinearGradientMode.Vertical))
            using (Pen resBorder = new Pen(Color.FromArgb(115, 185, 255), 1.5f))
            using (Font resFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            {
                g.FillPath(resBg, resPath);
                g.DrawPath(resBorder, resPath);
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("NEW MATCH", resFont, Brushes.White, restartBtnRect, sf);
            }
        }

        private void DrawPlayerHUDBlock(Graphics g, int playerNum, int startX, bool leftAligned, bool isActive, BallGroup group)
        {
            int avatarSize = 54;
            int barWidth = 340;
            Rectangle avatarRect = leftAligned
                ? new Rectangle(startX + barWidth + 10, 12, avatarSize, avatarSize)
                : new Rectangle(startX, 12, avatarSize, avatarSize);

            int infoX = leftAligned ? startX : startX + avatarSize + 10;

            using (GraphicsPath avPath = CreateRoundedRect(avatarRect, 10))
            using (SolidBrush avBg = new SolidBrush(playerNum == 1 ? Color.FromArgb(38, 128, 224) : Color.FromArgb(215, 65, 65)))
            {
                g.FillPath(avBg, avPath);
                using (Pen avRim = new Pen(isActive ? Color.FromArgb(85, 235, 95) : Color.FromArgb(80, 95, 120), isActive ? 3f : 1.5f))
                    g.DrawPath(avRim, avPath);
            }

            using (Font avFont = new Font("Segoe UI", 13, FontStyle.Bold))
            using (Font nameFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (Font tagFont = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            {
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString($"P{playerNum}", avFont, Brushes.White, avatarRect, sf);

                Rectangle nameBar = new Rectangle(infoX, 13, barWidth, 22);
                using (GraphicsPath nbPath = CreateRoundedRect(nameBar, 6))
                using (SolidBrush nbBg = new SolidBrush(Color.FromArgb(24, 34, 52)))
                    g.FillPath(nbBg, nbPath);

                string pName = $"Player {playerNum}";
                string statusText = isActive
                    ? (ballInHand ? "BALL IN HAND" : "YOUR TURN")
                    : (group == BallGroup.None ? "OPEN" : (group == BallGroup.Solids ? "SOLIDS" : "STRIPES"));

                if (leftAligned)
                {
                    g.DrawString(pName, nameFont, Brushes.White, infoX + 8, 15);
                    using (SolidBrush stBrush = new SolidBrush(isActive ? Color.FromArgb(110, 240, 120) : Color.LightSteelBlue))
                    {
                        StringFormat rightSf = new StringFormat { Alignment = StringAlignment.Far };
                        g.DrawString(statusText, tagFont, stBrush, new RectangleF(infoX, 17, barWidth - 8, 18), rightSf);
                    }
                }
                else
                {
                    StringFormat rightSf = new StringFormat { Alignment = StringAlignment.Far };
                    g.DrawString(pName, nameFont, Brushes.White, new RectangleF(infoX, 15, barWidth - 8, 20), rightSf);
                    using (SolidBrush stBrush = new SolidBrush(isActive ? Color.FromArgb(110, 240, 120) : Color.LightSteelBlue))
                        g.DrawString(statusText, tagFont, stBrush, infoX + 8, 17);
                }

                Rectangle trayRect = new Rectangle(infoX, 39, barWidth, 27);
                using (GraphicsPath trayPath = CreateRoundedRect(trayRect, 13))
                using (SolidBrush trayBg = new SolidBrush(Color.FromArgb(18, 26, 40)))
                using (Pen trayBorder = new Pen(Color.FromArgb(46, 62, 88), 1f))
                {
                    g.FillPath(trayBg, trayPath);
                    g.DrawPath(trayBorder, trayPath);
                }

                List<Ball> groupBalls = new List<Ball>();
                if (group == BallGroup.Solids)
                    groupBalls = balls.Where(b => !b.IsCue && !b.IsEight && !b.IsStriped).OrderBy(b => b.Number).ToList();
                else if (group == BallGroup.Stripes)
                    groupBalls = balls.Where(b => !b.IsCue && !b.IsEight && b.IsStriped).OrderBy(b => b.Number).ToList();

                float slotR = 9f;
                for (int i = 0; i < 7; i++)
                {
                    float cx = leftAligned
                        ? (trayRect.X + 20 + i * 26)
                        : (trayRect.Right - 20 - i * 26);
                    float cy = trayRect.Y + trayRect.Height / 2f;
                    RectangleF sr = new RectangleF(cx - slotR, cy - slotR, slotR * 2, slotR * 2);

                    if (i < groupBalls.Count && !groupBalls[i].Pocketed)
                    {
                        DrawMiniBall(g, groupBalls[i], sr);
                    }
                    else
                    {
                        using (SolidBrush emptySlot = new SolidBrush(Color.FromArgb(10, 15, 24)))
                        using (Pen slotRim = new Pen(Color.FromArgb(38, 50, 72), 1f))
                        {
                            g.FillEllipse(emptySlot, sr);
                            g.DrawEllipse(slotRim, sr);
                        }
                    }
                }
            }
        }

        private void DrawMiniBall(Graphics g, Ball b, RectangleF rect)
        {
            GraphicsState st = g.Save();
            using (GraphicsPath cp = new GraphicsPath())
            {
                cp.AddEllipse(rect);
                g.SetClip(cp);
                if (b.IsStriped)
                {
                    g.FillEllipse(Brushes.White, rect);
                    using (SolidBrush sb = new SolidBrush(b.Color))
                        g.FillRectangle(sb, rect.X, rect.Y + rect.Height * 0.25f, rect.Width, rect.Height * 0.5f);
                }
                else
                {
                    using (SolidBrush sb = new SolidBrush(b.Color))
                        g.FillEllipse(sb, rect);
                }

                float innerR = rect.Width * 0.24f;
                float cx = rect.X + rect.Width / 2f;
                float cy = rect.Y + rect.Height / 2f;
                g.FillEllipse(Brushes.White, cx - innerR, cy - innerR, innerR * 2, innerR * 2);
            }
            g.Restore(st);
            g.DrawEllipse(Pens.Black, rect);
        }

        private void DrawBallReturnTrack(Graphics g)
        {
            using (GraphicsPath trackPath = CreateRoundedRect(ballTrackRect, 14))
            using (SolidBrush trackBg = new SolidBrush(Color.FromArgb(18, 25, 38)))
            using (Pen outerRail = new Pen(Color.FromArgb(75, 92, 118), 2.5f))
            {
                g.FillPath(trackBg, trackPath);
                g.DrawPath(outerRail, trackPath);
            }

            RectangleF innerTrack = new RectangleF(ballTrackRect.X + 6, ballTrackRect.Y + 6, ballTrackRect.Width - 12, ballTrackRect.Height - 12);
            using (GraphicsPath innerPath = CreateRoundedRect(innerTrack, 10))
            using (Pen innerRail = new Pen(Color.FromArgb(45, 58, 78), 1.5f))
                g.DrawPath(innerRail, innerPath);

            using (Pen connector = new Pen(Color.FromArgb(75, 92, 118), 3f))
            {
                g.DrawLine(connector, tableOuter.Right - 4, ballTrackRect.Y + 18, ballTrackRect.X + 4, ballTrackRect.Y + 18);
                g.DrawLine(connector, tableOuter.Right - 4, ballTrackRect.Y + 32, ballTrackRect.X + 4, ballTrackRect.Y + 32);
            }

            var pocketedBalls = balls
                .Where(b => b.Pocketed && !b.IsCue)
                .OrderBy(b => b.PocketOrder)
                .ToList();

            float r = 12f;
            float cx = ballTrackRect.X + ballTrackRect.Width / 2f;
            for (int i = 0; i < pocketedBalls.Count; i++)
            {
                float cy = ballTrackRect.Bottom - 18 - i * (r * 2.05f);
                if (cy - r < ballTrackRect.Top + 10) break;
                RectangleF br = new RectangleF(cx - r, cy - r, r * 2, r * 2);
                DrawMiniBall(g, pocketedBalls[i], br);
            }
        }

        private void DrawTable(Graphics g)
        {
            RectangleF shadowRect = new RectangleF(tableOuter.X + 6, tableOuter.Y + 12, tableOuter.Width, tableOuter.Height);
            using (GraphicsPath shadowPath = CreateRoundedRect(shadowRect, 30))
            using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(145, 0, 0, 0)))
                g.FillPath(shadowBrush, shadowPath);

            using (GraphicsPath outerPath = CreateRoundedRect(tableOuter, 28))
            using (LinearGradientBrush woodBrush = new LinearGradientBrush(
                tableOuter,
                Color.FromArgb(148, 48, 34),
                Color.FromArgb(88, 24, 16),
                LinearGradientMode.Vertical))
            using (Pen outerRim = new Pen(Color.FromArgb(52, 16, 12), 2.5f))
            {
                g.FillPath(woodBrush, outerPath);
                g.DrawPath(outerRim, outerPath);
            }

            DrawCornerPlates(g);
            DrawRailDiamonds(g);

            RectangleF cushionFrame = new RectangleF(
                tableFelt.X - 9,
                tableFelt.Y - 9,
                tableFelt.Width + 18,
                tableFelt.Height + 18
            );

            using (SolidBrush cushionBlue = new SolidBrush(Color.FromArgb(18, 76, 134)))
                g.FillRectangle(cushionBlue, cushionFrame);

            using (GraphicsPath feltPath = new GraphicsPath())
            {
                feltPath.AddRectangle(tableFelt);
                using (PathGradientBrush pgb = new PathGradientBrush(feltPath))
                {
                    pgb.CenterColor = Color.FromArgb(46, 152, 212);
                    pgb.SurroundColors = new[] { Color.FromArgb(24, 98, 152) };
                    g.FillRectangle(pgb, tableFelt);
                }
            }

            using (Pen innerShadow = new Pen(Color.FromArgb(115, 8, 34, 62), 6f))
                g.DrawRectangle(innerShadow, tableFelt.X + 2, tableFelt.Y + 2, tableFelt.Width - 4, tableFelt.Height - 4);

            float headStringX = tableFelt.Left + tableFelt.Width * 0.25f;
            using (Pen linePen = new Pen(Color.FromArgb(65, 255, 255, 255), 1.4f))
                g.DrawLine(linePen, headStringX, tableFelt.Top, headStringX, tableFelt.Bottom);

            float footSpotX = tableFelt.Left + tableFelt.Width * 0.72f;
            float centerY = tableFelt.Top + tableFelt.Height * 0.5f;
            using (SolidBrush spotBrush = new SolidBrush(Color.FromArgb(95, 255, 255, 255)))
                g.FillEllipse(spotBrush, footSpotX - 3f, centerY - 3f, 6f, 6f);

            using (SolidBrush pocketHole = new SolidBrush(Color.FromArgb(10, 12, 16)))
            using (Pen pocketRim = new Pen(Color.FromArgb(42, 46, 54), 2.5f))
            {
                foreach (var p in pockets)
                {
                    float r = pocketRadius;
                    g.FillEllipse(pocketHole, p.X - r, p.Y - r, r * 2, r * 2);
                    g.DrawEllipse(pocketRim, p.X - r, p.Y - r, r * 2, r * 2);
                }
            }
        }

        private void DrawCornerPlates(Graphics g)
        {
            float size = 44f;
            PointF[] corners =
            {
                new PointF(tableOuter.Left, tableOuter.Top),
                new PointF(tableOuter.Right - size, tableOuter.Top),
                new PointF(tableOuter.Left, tableOuter.Bottom - size),
                new PointF(tableOuter.Right - size, tableOuter.Bottom - size)
            };

            using (LinearGradientBrush metalBrush = new LinearGradientBrush(
                new RectangleF(0, 0, size, size),
                Color.FromArgb(92, 98, 110),
                Color.FromArgb(46, 50, 58),
                LinearGradientMode.ForwardDiagonal))
            using (Pen metalRim = new Pen(Color.FromArgb(28, 30, 36), 1.5f))
            {
                foreach (var c in corners)
                {
                    RectangleF r = new RectangleF(c.X, c.Y, size, size);
                    using (GraphicsPath p = CreateRoundedRect(r, 18))
                    {
                        g.FillPath(metalBrush, p);
                        g.DrawPath(metalRim, p);
                    }
                }
            }
        }

        private void DrawRailDiamonds(Graphics g)
        {
            using (SolidBrush markerBrush = new SolidBrush(Color.FromArgb(225, 215, 195)))
            {
                float topY = tableOuter.Top + 14f;
                float botY = tableOuter.Bottom - 14f;

                for (int i = 1; i <= 7; i++)
                {
                    if (i == 4) continue;
                    float x = tableFelt.Left + (tableFelt.Width / 8f) * i;
                    g.FillEllipse(markerBrush, x - 2.5f, topY - 2.5f, 5f, 5f);
                    g.FillEllipse(markerBrush, x - 2.5f, botY - 2.5f, 5f, 5f);
                }

                float leftX = tableOuter.Left + 14f;
                float rightX = tableOuter.Right - 14f;
                for (int i = 1; i <= 3; i++)
                {
                    float y = tableFelt.Top + (tableFelt.Height / 4f) * i;
                    g.FillEllipse(markerBrush, leftX - 2.5f, y - 2.5f, 5f, 5f);
                    g.FillEllipse(markerBrush, rightX - 2.5f, y - 2.5f, 5f, 5f);
                }
            }
        }

        private void DrawBalls(Graphics g)
        {
            using (Font numFont = new Font("Segoe UI", 7.6f, FontStyle.Bold))
            {
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

                foreach (var b in balls)
                {
                    if (b.Pocketed) continue;

                    float d = b.Radius * 2;
                    RectangleF rect = new RectangleF(b.X - b.Radius, b.Y - b.Radius, d, d);

                    using (SolidBrush shadow = new SolidBrush(Color.FromArgb(95, 0, 14, 30)))
                        g.FillEllipse(shadow, rect.X + 2.8f, rect.Y + 3.2f, d, d);

                    GraphicsState state = g.Save();
                    using (GraphicsPath clipPath = new GraphicsPath())
                    {
                        clipPath.AddEllipse(rect);
                        g.SetClip(clipPath);

                        if (b.IsStriped)
                        {
                            using (SolidBrush baseWhite = new SolidBrush(Color.FromArgb(246, 246, 244)))
                                g.FillEllipse(baseWhite, rect);
                            using (SolidBrush stripeBrush = new SolidBrush(b.Color))
                                g.FillRectangle(stripeBrush, b.X - b.Radius, b.Y - b.Radius * 0.52f, d, b.Radius * 1.04f);
                        }
                        else
                        {
                            using (SolidBrush ballBrush = new SolidBrush(b.Color))
                                g.FillEllipse(ballBrush, rect);
                        }

                        if (!b.IsCue)
                        {
                            float innerR = b.Radius * 0.47f;
                            using (SolidBrush circleBrush = new SolidBrush(Color.FromArgb(248, 248, 245)))
                                g.FillEllipse(circleBrush, b.X - innerR, b.Y - innerR, innerR * 2, innerR * 2);
                            g.DrawString(b.Number.ToString(), numFont, Brushes.Black, rect, sf);
                        }

                        using (PathGradientBrush shadeBrush = new PathGradientBrush(clipPath))
                        {
                            shadeBrush.CenterPoint = new PointF(b.X - b.Radius * 0.35f, b.Y - b.Radius * 0.35f);
                            shadeBrush.CenterColor = Color.FromArgb(30, 255, 255, 255);
                            shadeBrush.SurroundColors = new[] { Color.FromArgb(80, 0, 0, 0) };
                            g.FillEllipse(shadeBrush, rect);
                        }

                        using (SolidBrush specular = new SolidBrush(Color.FromArgb(145, 255, 255, 255)))
                            g.FillEllipse(specular, b.X - b.Radius * 0.54f, b.Y - b.Radius * 0.64f, b.Radius * 0.46f, b.Radius * 0.28f);
                    }
                    g.Restore(state);

                    using (Pen outline = new Pen(Color.FromArgb(120, 0, 0, 0), 1f))
                        g.DrawEllipse(outline, rect);
                }
            }
        }

        private void DrawBallInHandRing(Graphics g)
        {
            Ball cue = balls.First(b => b.IsCue);
            using (Pen ringPen = new Pen(Color.FromArgb(255, 220, 80), 2.2f))
            {
                ringPen.DashStyle = DashStyle.Dash;
                g.DrawEllipse(ringPen, cue.X - cue.Radius - 5, cue.Y - cue.Radius - 5, (cue.Radius + 5) * 2, (cue.Radius + 5) * 2);
            }
        }

        private void DrawAimingSystem(Graphics g)
        {
            float nx = (float)Math.Cos(aimAngle);
            float ny = (float)Math.Sin(aimAngle);

            Ball cue = balls.First(b => b.IsCue);
            float hitDist = FindFirstHitDistance(cue, nx, ny, out Ball targetBall);
            PointF ghostCenter = new PointF(cue.X + nx * hitDist, cue.Y + ny * hitDist);

            using (Pen aimShadow = new Pen(Color.FromArgb(110, 0, 0, 0), 4.5f))
            using (Pen aimLine = new Pen(Color.FromArgb(245, 255, 255, 255), 2.5f))
            {
                g.DrawLine(aimShadow, cue.X, cue.Y, ghostCenter.X, ghostCenter.Y);
                g.DrawLine(aimLine, cue.X, cue.Y, ghostCenter.X, ghostCenter.Y);
            }

            using (Pen ghostShadow = new Pen(Color.FromArgb(110, 0, 0, 0), 4f))
            using (Pen ghostPen = new Pen(Color.FromArgb(245, 255, 255, 255), 2.2f))
            {
                g.DrawEllipse(ghostShadow, ghostCenter.X - cue.Radius, ghostCenter.Y - cue.Radius, cue.Radius * 2, cue.Radius * 2);
                g.DrawEllipse(ghostPen, ghostCenter.X - cue.Radius, ghostCenter.Y - cue.Radius, cue.Radius * 2, cue.Radius * 2);
            }

            if (targetBall != null)
            {
                float tdx = targetBall.X - ghostCenter.X;
                float tdy = targetBall.Y - ghostCenter.Y;
                float tlen = (float)Math.Sqrt(tdx * tdx + tdy * tdy);
                if (tlen > 0.01f)
                {
                    float tnx = tdx / tlen;
                    float tny = tdy / tlen;

                    using (Pen targetShadow = new Pen(Color.FromArgb(110, 0, 0, 0), 4.5f))
                    using (Pen targetLine = new Pen(Color.FromArgb(245, 255, 255, 255), 2.5f))
                    {
                        g.DrawLine(targetShadow, targetBall.X, targetBall.Y, targetBall.X + tnx * 130f, targetBall.Y + tny * 130f);
                        g.DrawLine(targetLine, targetBall.X, targetBall.Y, targetBall.X + tnx * 130f, targetBall.Y + tny * 130f);
                    }

                    float dot = nx * tnx + ny * tny;
                    float cueDeflectX = nx - dot * tnx;
                    float cueDeflectY = ny - dot * tny;
                    float defLen = (float)Math.Sqrt(cueDeflectX * cueDeflectX + cueDeflectY * cueDeflectY);
                    if (defLen > 0.05f)
                    {
                        cueDeflectX /= defLen;
                        cueDeflectY /= defLen;
                        float cueBranchLen = Math.Min(85f, 35f + defLen * 65f);
                        using (Pen deflectShadow = new Pen(Color.FromArgb(100, 0, 0, 0), 4f))
                        using (Pen deflectLine = new Pen(Color.FromArgb(225, 255, 255, 255), 2f))
                        {
                            g.DrawLine(deflectShadow, ghostCenter.X, ghostCenter.Y, ghostCenter.X + cueDeflectX * cueBranchLen, ghostCenter.Y + cueDeflectY * cueBranchLen);
                            g.DrawLine(deflectLine, ghostCenter.X, ghostCenter.Y, ghostCenter.X + cueDeflectX * cueBranchLen, ghostCenter.Y + cueDeflectY * cueBranchLen);
                        }
                    }
                }
            }

            float pullOffset = 20f + pullPower * 120f;
            float stickLength = 285f;
            PointF stickTip = new PointF(cue.X - nx * pullOffset, cue.Y - ny * pullOffset);
            PointF stickMid = new PointF(cue.X - nx * (pullOffset + stickLength * 0.56f), cue.Y - ny * (pullOffset + stickLength * 0.56f));
            PointF stickButt = new PointF(cue.X - nx * (pullOffset + stickLength), cue.Y - ny * (pullOffset + stickLength));

            using (Pen stickShadow = new Pen(Color.FromArgb(95, 0, 0, 0), 7.5f))
            {
                stickShadow.StartCap = LineCap.Round;
                stickShadow.EndCap = LineCap.Round;
                g.DrawLine(stickShadow, stickTip.X + 3, stickTip.Y + 4, stickButt.X + 3, stickButt.Y + 4);
            }

            using (Pen shaftPen = new Pen(Color.FromArgb(234, 212, 174), 5f))
            using (Pen buttPen = new Pen(Color.FromArgb(196, 174, 138), 6.5f))
            using (Pen darkInlay = new Pen(Color.FromArgb(26, 28, 34), 6.5f))
            using (Pen goldRing = new Pen(Color.FromArgb(232, 192, 82), 6.5f))
            using (Pen tipPen = new Pen(Color.FromArgb(65, 165, 225), 5f))
            {
                shaftPen.StartCap = LineCap.Round;
                buttPen.EndCap = LineCap.Round;

                g.DrawLine(shaftPen, stickTip, stickMid);
                g.DrawLine(buttPen, stickMid, stickButt);
                g.DrawLine(darkInlay, stickMid, new PointF(stickMid.X - nx * 16f, stickMid.Y - ny * 16f));
                g.DrawLine(goldRing, stickMid, new PointF(stickMid.X - nx * 4f, stickMid.Y - ny * 4f));
                g.DrawLine(tipPen, stickTip, new PointF(stickTip.X - nx * 8f, stickTip.Y - ny * 8f));
            }

            if (isPullingCue)
            {
                float barWidth = 92f;
                float barHeight = 9f;
                float bx = cue.X - barWidth / 2f;
                float by = cue.Y + cue.Radius + 16f;
                if (by + barHeight > tableFelt.Bottom)
                    by = cue.Y - cue.Radius - 25f;

                RectangleF bgRect = new RectangleF(bx, by, barWidth, barHeight);
                using (GraphicsPath barBgPath = CreateRoundedRect(bgRect, 4))
                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(215, 14, 20, 32)))
                    g.FillPath(bgBrush, barBgPath);

                if (pullPower > 0.01f)
                {
                    Color powerColor = Color.FromArgb(
                        (int)(75 + 175 * pullPower),
                        (int)(215 - 145 * pullPower),
                        55
                    );
                    float fillW = Math.Max(4f, (barWidth - 2f) * pullPower);
                    RectangleF fillRect = new RectangleF(bx + 1f, by + 1f, fillW, barHeight - 2f);
                    using (GraphicsPath fillPath = CreateRoundedRect(fillRect, 3))
                    using (SolidBrush fillBrush = new SolidBrush(powerColor))
                        g.FillPath(fillBrush, fillPath);
                }

                using (GraphicsPath borderPath = CreateRoundedRect(bgRect, 4))
                using (Pen borderPen = new Pen(Color.FromArgb(180, 255, 255, 255), 1.2f))
                    g.DrawPath(borderPen, borderPath);
            }
        }

        private float FindFirstHitDistance(Ball cue, float nx, float ny, out Ball hitBall)
        {
            hitBall = null;
            float maxDist = 1200f;

            if (nx > 0.0001f) maxDist = Math.Min(maxDist, (tableFelt.Right - cue.Radius - cue.X) / nx);
            else if (nx < -0.0001f) maxDist = Math.Min(maxDist, (tableFelt.Left + cue.Radius - cue.X) / nx);

            if (ny > 0.0001f) maxDist = Math.Min(maxDist, (tableFelt.Bottom - cue.Radius - cue.Y) / ny);
            else if (ny < -0.0001f) maxDist = Math.Min(maxDist, (tableFelt.Top + cue.Radius - cue.Y) / ny);

            foreach (var b in balls)
            {
                if (b.IsCue || b.Pocketed) continue;

                float ocx = b.X - cue.X;
                float ocy = b.Y - cue.Y;
                float proj = ocx * nx + ocy * ny;
                if (proj <= 0) continue;

                float perpSq = (ocx * ocx + ocy * ocy) - proj * proj;
                float sumR = cue.Radius + b.Radius;
                if (perpSq < sumR * sumR)
                {
                    float thc = (float)Math.Sqrt(sumR * sumR - perpSq);
                    float t = proj - thc;
                    if (t >= 0 && t < maxDist)
                    {
                        maxDist = t;
                        hitBall = b;
                    }
                }
            }

            return Math.Max(0, maxDist);
        }

        private void DrawGameOverBanner(Graphics g)
        {
            Rectangle bannerRect = new Rectangle(310, 300, 500, 120);
            using (GraphicsPath path = CreateRoundedRect(bannerRect, 16))
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(244, 18, 28, 46)))
            using (Pen border = new Pen(Color.FromArgb(245, 198, 64), 2.5f))
            using (Font winFont = new Font("Segoe UI", 18, FontStyle.Bold))
            using (Font subFont = new Font("Segoe UI", 10f, FontStyle.Regular))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);

                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(bannerTitle, winFont, Brushes.Gold, new RectangleF(bannerRect.X, bannerRect.Y + 14, bannerRect.Width, 40), sf);
                g.DrawString(bannerSubtitle, subFont, Brushes.WhiteSmoke, new RectangleF(bannerRect.X, bannerRect.Y + 54, bannerRect.Width, 24), sf);
                g.DrawString("Click NEW MATCH to play again", subFont, Brushes.LightSteelBlue, new RectangleF(bannerRect.X, bannerRect.Y + 80, bannerRect.Width, 24), sf);
            }
        }

        private GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
        {
            float d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}