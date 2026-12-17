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
        // Xaxi vichakner@: glxavor menyu, kanonner, xax, pauza
        private enum GameState
        {
            MainMenu,
            Rules,
            Playing,
            Paused
        }

        // Xaxacoxneri gnderi xmber@
        private enum BallGroup
        {
            None,
            Solids,
            Stripes
        }

        // Gndi tvyalner@ pahox nerqin das@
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

        private GameState currentState = GameState.MainMenu;

        private readonly List<Ball> balls = new List<Ball>();
        private readonly List<PointF> pockets = new List<PointF>();
        private readonly Timer gameTimer = new Timer();

        // Sexani ev gnderi chaper@
        private RectangleF tableOuter;
        private RectangleF tableFelt;
        private RectangleF ballTrackRect;
        private float pocketRadius = 23f;
        private float ballRadius = 13.5f;

        // Nshan brnelu ev harvaci uj@ hashvelu popoxakanner@
        private Point lastMousePos;
        private float aimAngle = 0f;
        private float targetAimAngle = 0f;
        private bool isPullingCue = false;
        private PointF pullStartPos;
        private float pullPower = 0f;
        private float targetPullPower = 0f;
        private const float MaxPullBackPixels = 190f;
        private const float MaxShotSpeed = 26f;

        // Yuraqanchyur qayli 30 vayrkyan taymer@
        private const float MaxTurnSeconds = 30f;
        private float turnTimeRemaining = MaxTurnSeconds;
        private DateTime lastTickTime = DateTime.Now;

        // Xaxi @ntacqi himnakan popoxakanner@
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

        // Patuhani chaper@ menyui ev xaxi hamar
        private readonly Size menuClientSize = new Size(520, 480);
        private readonly Size gameClientSize = new Size(1160, 680);

        // Glxavor menyui ev kanonneri kochakner@ (520x480 patuhani hamar)
        private Rectangle mainPlayBtnRect = new Rectangle(110, 215, 300, 54);
        private Rectangle mainRulesBtnRect = new Rectangle(110, 285, 300, 54);
        private Rectangle mainExitBtnRect = new Rectangle(110, 355, 300, 54);
        private Rectangle rulesBackBtnRect = new Rectangle(135, 395, 250, 48);

        // Xaxi verevi paneli ev pauzayi kochakner@ (1160x680 patuhani hamar)
        private Rectangle menuBtnRect = new Rectangle(24, 18, 44, 40);
        private Rectangle restartBtnRect = new Rectangle(1020, 18, 114, 40);
        private Rectangle pauseResumeBtnRect = new Rectangle(440, 290, 280, 48);
        private Rectangle pauseRestartBtnRect = new Rectangle(440, 352, 280, 48);
        private Rectangle pauseToMenuBtnRect = new Rectangle(440, 414, 280, 48);

        public Form1()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            this.KeyPreview = true;
            this.BackColor = Color.FromArgb(14, 21, 33);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;

            SetupTable();
            ResetGame();
            SwitchToMenuMode();

            // Xaxi cikl@ gortsum e amen 15 milivayrkyan@ mek
            lastTickTime = DateTime.Now;
            gameTimer.Interval = 15;
            gameTimer.Tick += GameLoop;
            gameTimer.Start();

            this.MouseDown += OnMouseDown;
            this.MouseMove += OnMouseMove;
            this.MouseUp += OnMouseUp;
            this.MouseWheel += OnMouseWheel;
            this.KeyDown += OnKeyDown;
            this.Paint += OnPaint;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }

        private void SwitchToMenuMode()
        {
            // Ancum e poqr menyu rejimin (sexan@ chi cuyc trvum)
            currentState = GameState.MainMenu;
            isPullingCue = false;
            pullPower = 0f;
            targetPullPower = 0f;
            this.Text = "8 Ball Pool - Menu";
            this.ClientSize = menuClientSize;
            this.CenterToScreen();
            Invalidate();
        }

        private void SwitchToGameMode()
        {
            // Ancum e mec xaxi rejimin ev sksum e nor xax
            this.Text = "8 Ball Pool - Game";
            this.ClientSize = gameClientSize;
            this.CenterToScreen();
            ResetGame();
            currentState = GameState.Playing;
            Invalidate();
        }

        private void SetupTable()
        {
            // Sexani artaqin ev nerqin dashti chaper@
            tableOuter = new RectangleF(85, 96, 945, 535);
            float cushion = 38f;
            tableFelt = new RectangleF(
                tableOuter.X + cushion,
                tableOuter.Y + cushion,
                tableOuter.Width - cushion * 2,
                tableOuter.Height - cushion * 2
            );

            // Xpac gnderi veradardzi gci chaper@
            ballTrackRect = new RectangleF(1055, 165, 42, 466);

            // 6 luzeri texer@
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
            // Amen inch berum e skzbnakan vichakin nor xaxi hamar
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
            targetPullPower = 0f;
            aimAngle = 0f;
            targetAimAngle = 0f;
            pocketCounter = 0;
            bannerTitle = "";
            bannerSubtitle = "";
            turnTimeRemaining = MaxTurnSeconds;
            lastTickTime = DateTime.Now;

            // Spitak gndi (bitoki) skzbnakan dirq@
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

            // 15 gnderi dasavorutyun@ erankyunov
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
            // Hashvum e ancac jamanak@ taymeri hamar
            DateTime now = DateTime.Now;
            float elapsedSeconds = (float)(now - lastTickTime).TotalSeconds;
            lastTickTime = now;

            if (elapsedSeconds > 0.1f) elapsedSeconds = 0.1f;

            if (currentState != GameState.Playing || gameOver) return;

            bool needsRedraw = false;

            if (ballsMoving)
            {
                // Fizikayi chshtutyan hamar amen kadr@ bajannvum e 6 entaqayleri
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

                needsRedraw = true;
            }
            else
            {
                // Qayli jamanak@ nvazum e minchev 0
                turnTimeRemaining -= elapsedSeconds;
                if (turnTimeRemaining <= 0f)
                {
                    turnTimeRemaining = MaxTurnSeconds;
                    HandleTurnTimeout();
                }
                needsRedraw = true;

                // Sahun nshan brnel ev harvaci ujin hamakarg
                if (!ballInHand)
                {
                    float angleDiff = NormalizeAngle(targetAimAngle - aimAngle);
                    if (Math.Abs(angleDiff) > 0.00005f)
                    {
                        aimAngle = NormalizeAngle(aimAngle + angleDiff * 0.28f);
                    }

                    float powerDiff = targetPullPower - pullPower;
                    if (Math.Abs(powerDiff) > 0.0005f)
                    {
                        pullPower += powerDiff * 0.35f;
                    }
                }
            }

            if (needsRedraw)
            {
                Invalidate();
            }
        }

        private void HandleTurnTimeout()
        {
            // Jamanak@ verjanalis qayln ancnum e myus xaxacoxin
            isPullingCue = false;
            targetPullPower = 0f;
            pullPower = 0f;
            validPotThisTurn = false;
            foulThisTurn = false;

            Ball cue = balls.First(b => b.IsCue);
            if (cue.Pocketed)
            {
                cue.Pocketed = false;
                cue.Vx = 0;
                cue.Vy = 0;
                PlaceCueBallDefault(cue);
            }

            ballInHand = true;
            currentPlayer = currentPlayer == 1 ? 2 : 1;
            turnTimeRemaining = MaxTurnSeconds;
            SnapAimToMouse();
        }

        private float NormalizeAngle(float angle)
        {
            while (angle > (float)Math.PI) angle -= (float)(Math.PI * 2);
            while (angle < -(float)Math.PI) angle += (float)(Math.PI * 2);
            return angle;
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
            // Shpman uz@ dandaxecnum e gnder@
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
            // Sexani pateric gnderi andradardzum@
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
            // Gnderi mimyanc baxman fizika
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
            // Stugum enq ardyoq voreve gund @nkel e luzi mej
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
                            // Spitak gund@ @nkav - fol
                            foulThisTurn = true;
                        }
                        else if (b.IsEight)
                        {
                            // Sev 8-rd gund@ @nkav - xaxn avartvum e
                            gameOver = true;
                            BallGroup activeGroup = currentPlayer == 1 ? player1Group : player2Group;
                            int remainingGroupBalls = activeGroup == BallGroup.None
                                ? 7
                                : balls.Count(x => !x.Pocketed && !x.IsCue && !x.IsEight &&
                                    ((activeGroup == BallGroup.Solids && !x.IsStriped) || (activeGroup == BallGroup.Stripes && x.IsStriped)));

                            if (remainingGroupBalls == 0 && !foulThisTurn)
                            {
                                bannerTitle = $"ИГРОК {currentPlayer} ПОБЕДИЛ!";
                                bannerSubtitle = "8-й шар забит по правилам";
                            }
                            else
                            {
                                int winner = currentPlayer == 1 ? 2 : 1;
                                bannerTitle = $"ИГРОК {winner} ПОБЕДИЛ!";
                                bannerSubtitle = foulThisTurn ? "Фол на 8-м шаре" : "8-й шар забит раньше времени";
                            }
                        }
                        else
                        {
                            // Arajin xpac gndov voroshvum en xaxacoxneri xmber@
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
            turnTimeRemaining = MaxTurnSeconds;
            SnapAimToMouse();
        }

        private void PlaceCueBallDefault(Ball cue)
        {
            // Bitok@ texadrum e azat texum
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

        private void SnapAimToMouse()
        {
            Ball cue = balls.First(b => b.IsCue);
            if (cue.Pocketed) return;
            float dx = lastMousePos.X - cue.X;
            float dy = lastMousePos.Y - cue.Y;
            if (Math.Abs(dx) > 0.1f || Math.Abs(dy) > 0.1f)
            {
                targetAimAngle = (float)Math.Atan2(dy, dx);
                aimAngle = targetAimAngle;
            }
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            // Esc stexn@ bacum kam pakum e pauzan ev kanonner@
            if (e.KeyCode == Keys.Escape)
            {
                if (currentState == GameState.Playing)
                {
                    isPullingCue = false;
                    targetPullPower = 0f;
                    pullPower = 0f;
                    currentState = GameState.Paused;
                    Invalidate();
                }
                else if (currentState == GameState.Paused)
                {
                    lastTickTime = DateTime.Now;
                    currentState = GameState.Playing;
                    Invalidate();
                }
                else if (currentState == GameState.Rules)
                {
                    currentState = GameState.MainMenu;
                    Invalidate();
                }
            }
        }

        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            lastMousePos = e.Location;

            if (currentState == GameState.MainMenu)
            {
                if (e.Button != MouseButtons.Left) return;

                if (mainPlayBtnRect.Contains(e.Location))
                {
                    SwitchToGameMode();
                }
                else if (mainRulesBtnRect.Contains(e.Location))
                {
                    currentState = GameState.Rules;
                    Invalidate();
                }
                else if (mainExitBtnRect.Contains(e.Location))
                {
                    Application.Exit();
                }
                return;
            }

            if (currentState == GameState.Rules)
            {
                if (e.Button == MouseButtons.Left && rulesBackBtnRect.Contains(e.Location))
                {
                    currentState = GameState.MainMenu;
                    Invalidate();
                }
                return;
            }

            if (currentState == GameState.Paused)
            {
                if (e.Button != MouseButtons.Left) return;

                if (pauseResumeBtnRect.Contains(e.Location) || menuBtnRect.Contains(e.Location))
                {
                    lastTickTime = DateTime.Now;
                    currentState = GameState.Playing;
                    Invalidate();
                }
                else if (pauseRestartBtnRect.Contains(e.Location))
                {
                    ResetGame();
                    currentState = GameState.Playing;
                    Invalidate();
                }
                else if (pauseToMenuBtnRect.Contains(e.Location))
                {
                    SwitchToMenuMode();
                }
                return;
            }

            // Aj klik@ chexarkum e harvac@
            if (e.Button == MouseButtons.Right && isPullingCue)
            {
                isPullingCue = false;
                targetPullPower = 0f;
                return;
            }

            if (e.Button != MouseButtons.Left) return;

            // Verevi dzax kanach kochak@ bacum e pauzan
            if (menuBtnRect.Contains(e.Location))
            {
                isPullingCue = false;
                targetPullPower = 0f;
                pullPower = 0f;
                currentState = GameState.Paused;
                Invalidate();
                return;
            }

            if (restartBtnRect.Contains(e.Location))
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
                    SnapAimToMouse();
                    Invalidate();
                }
                return;
            }

            isPullingCue = true;
            pullStartPos = e.Location;
            targetPullPower = 0f;
            pullPower = 0f;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            lastMousePos = e.Location;

            if (currentState != GameState.Playing)
            {
                Invalidate();
                return;
            }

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
                // Kiy@ het qashelov hashvum enq harvaci uj@
                float backDirX = -(float)Math.Cos(aimAngle);
                float backDirY = -(float)Math.Sin(aimAngle);

                float dragX = e.X - pullStartPos.X;
                float dragY = e.Y - pullStartPos.Y;

                float pullProjection = dragX * backDirX + dragY * backDirY;
                float clampedPull = Math.Max(0f, Math.Min(MaxPullBackPixels, pullProjection));
                targetPullPower = clampedPull / MaxPullBackPixels;
            }
            else
            {
                Ball cue = balls.First(b => b.IsCue);
                if (!cue.Pocketed)
                {
                    float dx = e.X - cue.X;
                    float dy = e.Y - cue.Y;
                    if (dx * dx + dy * dy > 4f)
                    {
                        float newAngle = (float)Math.Atan2(dy, dx);
                        if ((Control.ModifierKeys & Keys.Shift) == Keys.Shift)
                        {
                            float delta = NormalizeAngle(newAngle - targetAimAngle);
                            targetAimAngle = NormalizeAngle(targetAimAngle + delta * 0.18f);
                        }
                        else
                        {
                            targetAimAngle = newAngle;
                        }
                    }
                }
            }
        }

        private void OnMouseUp(object sender, MouseEventArgs e)
        {
            if (currentState != GameState.Playing) return;
            if (e.Button != MouseButtons.Left || !isPullingCue) return;

            isPullingCue = false;
            float finalPower = targetPullPower;

            if (finalPower > 0.04f)
            {
                // Harvacum enq spitak gndin
                float speed = finalPower * MaxShotSpeed;
                Ball cue = balls.First(b => b.IsCue);

                cue.Vx = (float)Math.Cos(aimAngle) * speed;
                cue.Vy = (float)Math.Sin(aimAngle) * speed;

                ballsMoving = true;
                validPotThisTurn = false;
                foulThisTurn = false;
            }

            targetPullPower = 0f;
            pullPower = 0f;
            Invalidate();
        }

        private void OnMouseWheel(object sender, MouseEventArgs e)
        {
            // Mkniki anivov kiy@ shat chshgrit pttum enq
            if (currentState != GameState.Playing || ballsMoving || gameOver || ballInHand || isPullingCue) return;
            float step = (Control.ModifierKeys & Keys.Shift) == Keys.Shift ? 0.0012f : 0.0045f;
            targetAimAngle = NormalizeAngle(targetAimAngle + (e.Delta > 0 ? -step : step));
        }

        private void OnPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            DrawBackground(g);

            // Menyui ev kanonneri rejimnerum xaxi sexan@ @ndhanrapes chi nkarvum
            if (currentState == GameState.MainMenu)
            {
                DrawMainMenuScreen(g);
                return;
            }

            if (currentState == GameState.Rules)
            {
                DrawRulesScreen(g);
                return;
            }

            DrawTopHUD(g);
            DrawBallReturnTrack(g);
            DrawTable(g);
            DrawBalls(g);

            if (!ballsMoving && !gameOver && currentState == GameState.Playing)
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

            if (currentState == GameState.Paused)
            {
                DrawPauseOverlay(g);
            }
        }

        private void DrawMainMenuScreen(Graphics g)
        {
            // Dekorativ voskeguyn shrjanak patuhani shurj
            Rectangle outerFrame = new Rectangle(18, 18, this.ClientSize.Width - 36, this.ClientSize.Height - 36);
            using (GraphicsPath framePath = CreateRoundedRect(outerFrame, 20))
            using (Pen framePen = new Pen(Color.FromArgb(130, 235, 188, 62), 1.8f))
            {
                g.DrawPath(framePen, framePath);
            }

            // Sev 8-rd gndi logotip@ verevum
            Rectangle badge = new Rectangle(228, 48, 64, 64);
            using (SolidBrush eightCircle = new SolidBrush(Color.FromArgb(22, 24, 30)))
            using (Pen eightRim = new Pen(Color.Gold, 2.8f))
            using (Font eightFont = new Font("Segoe UI", 18, FontStyle.Bold))
            {
                g.FillEllipse(eightCircle, badge);
                g.DrawEllipse(eightRim, badge);
                Rectangle innerWhite = new Rectangle(243, 63, 34, 34);
                g.FillEllipse(Brushes.White, innerWhite);
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("8", eightFont, Brushes.Black, innerWhite, sf);
            }

            using (Font titleFont = new Font("Segoe UI", 24, FontStyle.Bold))
            using (Font subFont = new Font("Segoe UI", 10, FontStyle.Bold))
            {
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("8 BALL POOL", titleFont, Brushes.White, new RectangleF(0, 122, this.ClientSize.Width, 42), sf);
                g.DrawString("DESKTOP EDITION", subFont, Brushes.Gold, new RectangleF(0, 162, this.ClientSize.Width, 24), sf);
            }

            DrawMenuButton(g, mainPlayBtnRect, "ИГРАТЬ ВДВОЕМ", Color.FromArgb(46, 178, 76), Color.FromArgb(28, 126, 48), mainPlayBtnRect.Contains(lastMousePos));
            DrawMenuButton(g, mainRulesBtnRect, "ПРАВИЛА", Color.FromArgb(42, 120, 208), Color.FromArgb(26, 78, 148), mainRulesBtnRect.Contains(lastMousePos));
            DrawMenuButton(g, mainExitBtnRect, "ВЫХОД", Color.FromArgb(185, 52, 52), Color.FromArgb(130, 32, 32), mainExitBtnRect.Contains(lastMousePos));
        }

        private void DrawRulesScreen(Graphics g)
        {
            Rectangle outerFrame = new Rectangle(18, 18, this.ClientSize.Width - 36, this.ClientSize.Height - 36);
            using (GraphicsPath framePath = CreateRoundedRect(outerFrame, 20))
            using (Pen framePen = new Pen(Color.FromArgb(130, 115, 175, 245), 1.8f))
            {
                g.DrawPath(framePen, framePath);
            }

            using (Font headerFont = new Font("Segoe UI", 17, FontStyle.Bold))
            using (Font secFont = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (Font bodyFont = new Font("Segoe UI", 9.3f, FontStyle.Regular))
            {
                StringFormat sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("ПРАВИЛА И УПРАВЛЕНИЕ", headerFont, Brushes.Gold, new RectangleF(0, 38, this.ClientSize.Width, 34), sfCenter);

                float lx = 44;
                float y = 86;

                g.DrawString("Правила (8-Ball):", secFont, Brushes.LightSkyBlue, lx, y);
                y += 24;
                g.DrawString("• Два игрока ходят по очереди. Первый шар выбирает", bodyFont, Brushes.WhiteSmoke, lx, y);
                y += 20;
                g.DrawString("  группу: сплошные (1–7) или полосатые (9–15).", bodyFont, Brushes.WhiteSmoke, lx, y);
                y += 24;
                g.DrawString("• На каждый удар даётся 30 секунд.", bodyFont, Brushes.WhiteSmoke, lx, y);
                y += 24;
                g.DrawString("• Забитие белого битка — фол (биток в руке соперника).", bodyFont, Brushes.WhiteSmoke, lx, y);
                y += 24;
                g.DrawString("• Чёрный 8-й шар забивается только последним.", bodyFont, Brushes.WhiteSmoke, lx, y);

                y += 34;
                g.DrawString("Управление:", secFont, Brushes.LightSkyBlue, lx, y);
                y += 24;
                g.DrawString("• Мышь — наведение (Колёсико / Shift — точно).", bodyFont, Brushes.WhiteSmoke, lx, y);
                y += 22;
                g.DrawString("• Зажать ЛКМ и оттянуть — сила удара, отпустить — удар.", bodyFont, Brushes.WhiteSmoke, lx, y);
                y += 22;
                g.DrawString("• ПКМ при оттяжке — отмена. Esc — пауза.", bodyFont, Brushes.WhiteSmoke, lx, y);
            }

            DrawMenuButton(g, rulesBackBtnRect, "НАЗАД В МЕНЮ", Color.FromArgb(46, 178, 76), Color.FromArgb(28, 126, 48), rulesBackBtnRect.Contains(lastMousePos));
        }

        private void DrawPauseOverlay(Graphics g)
        {
            // Pauzayi mtnacvac fon ev qart@
            using (SolidBrush dimBrush = new SolidBrush(Color.FromArgb(175, 8, 12, 22)))
                g.FillRectangle(dimBrush, this.ClientRectangle);

            Rectangle card = new Rectangle(390, 195, 380, 295);
            using (GraphicsPath cardPath = CreateRoundedRect(card, 18))
            using (LinearGradientBrush cardBg = new LinearGradientBrush(card, Color.FromArgb(245, 22, 34, 54), Color.FromArgb(245, 14, 22, 36), LinearGradientMode.Vertical))
            using (Pen cardBorder = new Pen(Color.FromArgb(235, 188, 62), 2.2f))
            {
                g.FillPath(cardBg, cardPath);
                g.DrawPath(cardBorder, cardPath);
            }

            using (Font titleFont = new Font("Segoe UI", 18, FontStyle.Bold))
            using (Font subFont = new Font("Segoe UI", 9.5f, FontStyle.Regular))
            {
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("ПАУЗА", titleFont, Brushes.White, new RectangleF(card.X, card.Y + 18, card.Width, 36), sf);
                g.DrawString("Игра приостановлена", subFont, Brushes.LightSteelBlue, new RectangleF(card.X, card.Y + 52, card.Width, 22), sf);
            }

            DrawMenuButton(g, pauseResumeBtnRect, "ПРОДОЛЖИТЬ", Color.FromArgb(46, 178, 76), Color.FromArgb(28, 126, 48), pauseResumeBtnRect.Contains(lastMousePos));
            DrawMenuButton(g, pauseRestartBtnRect, "НОВАЯ ИГРА", Color.FromArgb(42, 120, 208), Color.FromArgb(26, 78, 148), pauseRestartBtnRect.Contains(lastMousePos));
            DrawMenuButton(g, pauseToMenuBtnRect, "ВЫЙТИ В МЕНЮ", Color.FromArgb(185, 52, 52), Color.FromArgb(130, 32, 32), pauseToMenuBtnRect.Contains(lastMousePos));
        }

        private void DrawMenuButton(Graphics g, Rectangle rect, string text, Color topColor, Color bottomColor, bool hovered)
        {
            Color c1 = hovered ? ControlPaint.Light(topColor, 0.15f) : topColor;
            Color c2 = hovered ? ControlPaint.Light(bottomColor, 0.15f) : bottomColor;

            using (GraphicsPath path = CreateRoundedRect(rect, 12))
            using (LinearGradientBrush bg = new LinearGradientBrush(rect, c1, c2, LinearGradientMode.Vertical))
            using (Pen border = new Pen(hovered ? Color.White : Color.FromArgb(140, 255, 255, 255), hovered ? 2f : 1.2f))
            using (Font font = new Font("Segoe UI", 11f, FontStyle.Bold))
            {
                g.FillPath(bg, path);
                g.DrawPath(border, path);
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(text, font, Brushes.White, rect, sf);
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
            // Verevi panel@ xaxacoxneri u kochakneri hamar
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

            float timeFraction = Math.Max(0f, Math.Min(1f, turnTimeRemaining / MaxTurnSeconds));
            Color timerColor = GetTimerColor(timeFraction);

            // Aktiv xaxacoxi avatari shurj jamanaki shrinking gic@
            if (isActive)
            {
                Rectangle outerRing = new Rectangle(avatarRect.X - 4, avatarRect.Y - 4, avatarRect.Width + 8, avatarRect.Height + 8);
                using (GraphicsPath bgRingPath = CreateRoundedRect(outerRing, 13))
                using (Pen bgRingPen = new Pen(Color.FromArgb(40, 52, 74), 4.5f))
                {
                    g.DrawPath(bgRingPen, bgRingPath);
                }

                float drawFraction = ballsMoving ? 1f : timeFraction;
                Color ringColor = ballsMoving ? Color.FromArgb(72, 224, 96) : timerColor;
                DrawAvatarTimerRing(g, outerRing, 13f, drawFraction, ringColor, 4.5f);
            }

            using (GraphicsPath avPath = CreateRoundedRect(avatarRect, 10))
            using (SolidBrush avBg = new SolidBrush(playerNum == 1 ? Color.FromArgb(38, 128, 224) : Color.FromArgb(215, 65, 65)))
            {
                g.FillPath(avBg, avPath);
                using (Pen avRim = new Pen(Color.FromArgb(70, 85, 110), 1.5f))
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
                int secLeft = Math.Max(0, (int)Math.Ceiling(turnTimeRemaining));
                string statusText = isActive
                    ? (ballsMoving ? "SHOT..." : (ballInHand ? $"BALL IN HAND ({secLeft}s)" : $"YOUR TURN ({secLeft}s)"))
                    : (group == BallGroup.None ? "OPEN" : (group == BallGroup.Solids ? "SOLIDS" : "STRIPES"));

                Color statusColor = isActive
                    ? (ballsMoving ? Color.FromArgb(110, 240, 120) : timerColor)
                    : Color.LightSteelBlue;

                if (leftAligned)
                {
                    g.DrawString(pName, nameFont, Brushes.White, infoX + 8, 15);
                    using (SolidBrush stBrush = new SolidBrush(statusColor))
                    {
                        StringFormat rightSf = new StringFormat { Alignment = StringAlignment.Far };
                        g.DrawString(statusText, tagFont, stBrush, new RectangleF(infoX, 17, barWidth - 8, 18), rightSf);
                    }
                }
                else
                {
                    StringFormat rightSf = new StringFormat { Alignment = StringAlignment.Far };
                    g.DrawString(pName, nameFont, Brushes.White, new RectangleF(infoX, 15, barWidth - 8, 20), rightSf);
                    using (SolidBrush stBrush = new SolidBrush(statusColor))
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

        private Color GetTimerColor(float fraction)
        {
            // Guyn@ kanachic poxvum e dexin, apa karmir
            if (fraction > 0.5f)
            {
                float t = (1f - fraction) * 2f;
                int r = (int)(65 + (245 - 65) * t);
                int g = (int)(225 + (205 - 225) * t);
                int b = (int)(90 + (40 - 90) * t);
                return Color.FromArgb(r, g, b);
            }
            else
            {
                float t = (0.5f - fraction) * 2f;
                int r = (int)(245 + (235 - 245) * t);
                int g = (int)(205 + (52 - 205) * t);
                int b = (int)(40 + (52 - 40) * t);
                return Color.FromArgb(r, g, b);
            }
        }

        private void DrawAvatarTimerRing(Graphics g, RectangleF rect, float radius, float fraction, Color color, float thickness)
        {
            if (fraction <= 0.002f) return;

            float d = radius * 2f;
            float w = rect.Width - d;
            float h = rect.Height - d;
            float arcLen = (float)(Math.PI * radius * 0.5);

            float[] segLens =
            {
                w * 0.5f,
                arcLen,
                h,
                arcLen,
                w,
                arcLen,
                h,
                arcLen,
                w * 0.5f
            };

            float totalLen = segLens.Sum();
            float remaining = totalLen * Math.Min(1f, fraction);

            using (GraphicsPath path = new GraphicsPath())
            using (Pen pen = new Pen(color, thickness))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                float midX = rect.X + rect.Width * 0.5f;

                if (remaining > 0f)
                {
                    float len = Math.Min(remaining, segLens[0]);
                    path.AddLine(midX, rect.Y, midX + len, rect.Y);
                    remaining -= len;
                }

                if (remaining > 0f)
                {
                    float len = Math.Min(remaining, segLens[1]);
                    float sweep = 90f * (len / segLens[1]);
                    path.AddArc(rect.Right - d, rect.Y, d, d, 270f, sweep);
                    remaining -= len;
                }

                if (remaining > 0f)
                {
                    float len = Math.Min(remaining, segLens[2]);
                    path.AddLine(rect.Right, rect.Y + radius, rect.Right, rect.Y + radius + len);
                    remaining -= len;
                }

                if (remaining > 0f)
                {
                    float len = Math.Min(remaining, segLens[3]);
                    float sweep = 90f * (len / segLens[3]);
                    path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, sweep);
                    remaining -= len;
                }

                if (remaining > 0f)
                {
                    float len = Math.Min(remaining, segLens[4]);
                    path.AddLine(rect.Right - radius, rect.Bottom, rect.Right - radius - len, rect.Bottom);
                    remaining -= len;
                }

                if (remaining > 0f)
                {
                    float len = Math.Min(remaining, segLens[5]);
                    float sweep = 90f * (len / segLens[5]);
                    path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, sweep);
                    remaining -= len;
                }

                if (remaining > 0f)
                {
                    float len = Math.Min(remaining, segLens[6]);
                    path.AddLine(rect.X, rect.Bottom - radius, rect.X, rect.Bottom - radius - len);
                    remaining -= len;
                }

                if (remaining > 0f)
                {
                    float len = Math.Min(remaining, segLens[7]);
                    float sweep = 90f * (len / segLens[7]);
                    path.AddArc(rect.X, rect.Y, d, d, 180f, sweep);
                    remaining -= len;
                }

                if (remaining > 0f)
                {
                    float len = Math.Min(remaining, segLens[8]);
                    path.AddLine(rect.X + radius, rect.Y, rect.X + radius + len, rect.Y);
                }

                g.DrawPath(pen, path);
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
            // Aj koxmum xpac gnderi sharq@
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
            // Sexani stver@, payte shrjanak@ ev kapuyt ktor@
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
            // Sexani vra bolor chxpac gnderi nkarum@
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
            // Bitok@ dzerqum exac jamanak dexin shrjanak@
            Ball cue = balls.First(b => b.IsCue);
            using (Pen ringPen = new Pen(Color.FromArgb(255, 220, 80), 2.2f))
            {
                ringPen.DashStyle = DashStyle.Dash;
                g.DrawEllipse(ringPen, cue.X - cue.Radius - 5, cue.Y - cue.Radius - 5, (cue.Radius + 5) * 2, (cue.Radius + 5) * 2);
            }
        }

        private void DrawAimingSystem(Graphics g)
        {
            // Nshan brnelu gcer@, kiy@ ev ujin cucich@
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
            // Hashvum e minchev arajin gndin kam patin exac heravorutyun@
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
            // Xaxi avarti haxtox@ cuyc tvox patuhan@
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
                g.DrawString("Нажмите NEW MATCH или кнопку меню", subFont, Brushes.LightSteelBlue, new RectangleF(bannerRect.X, bannerRect.Y + 80, bannerRect.Width, 24), sf);
            }
        }

        private GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
        {
            // Kloracvac ankyunnerov uxxankyun sarqox funkcia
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