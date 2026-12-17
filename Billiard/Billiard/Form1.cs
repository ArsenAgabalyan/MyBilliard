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
        // Xaxi vichakner@ ev gnderi xmber@
        private enum GameState { MainMenu, Rules, Playing, Paused }
        private enum BallGroup { None, Solids, Stripes }

        // Gndi tvyalner@ pahox nerqin das@
        private class Ball
        {
            public int Number, PocketOrder;
            public float X, Y, Vx, Vy, Radius;
            public Color Color;
            public bool IsStriped, IsCue, IsEight, Pocketed;
        }

        // Himnakan popoxakanner ev cucakner
        private GameState currentState = GameState.MainMenu;
        private readonly List<Ball> balls = new List<Ball>();
        private readonly List<PointF> pockets = new List<PointF>();
        private readonly Timer gameTimer = new Timer();

        // Sexani, dashti ev gnderi chaper@
        private RectangleF tableOuter, tableFelt, ballTrackRect;
        private float pocketRadius = 21f, pocketDrawRadius = 24f, ballRadius = 13.5f;

        // Nshan brnelu ev harvaci uj@ hashvelu popoxakanner@
        private Point lastMousePos;
        private PointF pullStartPos;
        private float aimAngle, targetAimAngle, pullPower, targetPullPower;
        private bool isPullingCue, ballsMoving, ballInHand, validPotThisTurn, foulThisTurn, gameOver;
        private const float MaxPullBackPixels = 190f, MaxShotSpeed = 26f, MaxTurnSeconds = 30f;

        // Yuraqanchyur qayli 30 vayrkyan taymer@
        private float turnTimeRemaining = MaxTurnSeconds;
        private DateTime lastTickTime = DateTime.Now;

        // Xaxi @ntacqi tvyalner@
        private int currentPlayer = 1, pocketCounter;
        private BallGroup player1Group = BallGroup.None, player2Group = BallGroup.None;
        private string bannerTitle = "", bannerSubtitle = "";

        // Patuhani chaper@ ev bolor kochakneri kordinatner@
        private readonly Size menuClientSize = new Size(520, 480), gameClientSize = new Size(1160, 680);
        private Rectangle mainPlayBtnRect = new Rectangle(110, 215, 300, 54),
            mainRulesBtnRect = new Rectangle(110, 285, 300, 54),
            mainExitBtnRect = new Rectangle(110, 355, 300, 54),
            rulesBackBtnRect = new Rectangle(135, 395, 250, 48),
            menuBtnRect = new Rectangle(24, 18, 46, 46),
            restartBtnRect = new Rectangle(1046, 18, 90, 46),
            pauseResumeBtnRect = new Rectangle(440, 290, 280, 48),
            pauseRestartBtnRect = new Rectangle(440, 352, 280, 48),
            pauseToMenuBtnRect = new Rectangle(440, 414, 280, 48);

        public Form1()
        {
            // Formayi skzbnakan kargavorumner@
            InitializeComponent();
            DoubleBuffered = KeyPreview = true;
            BackColor = Color.FromArgb(14, 21, 33);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            // Sexani ev xaxi patrastum
            SetupTable();
            ResetGame();
            SwitchToMenuMode();

            // Xaxi cikl@ gortsum e amen 15 milivayrkyan@ mek
            lastTickTime = DateTime.Now;
            gameTimer.Interval = 15;
            gameTimer.Tick += GameLoop;
            gameTimer.Start();

            // Mkniki ev stexnashari iradardzutyunner@
            MouseDown += OnMouseDown;
            MouseMove += OnMouseMove;
            MouseUp += OnMouseUp;
            MouseWheel += OnMouseWheel;
            KeyDown += OnKeyDown;
            Paint += OnPaint;
        }

        private void Form1_Load(object sender, EventArgs e) { }

        private void SwitchToMenuMode()
        {
            // Ancum e poqr menyu rejimin
            currentState = GameState.MainMenu;
            isPullingCue = false;
            pullPower = targetPullPower = 0f;
            Text = "8 Ball Pool - Menu";
            ClientSize = menuClientSize;
            CenterToScreen();
            Invalidate();
        }

        private void SwitchToGameMode()
        {
            // Ancum e mec xaxi rejimin ev sksum e nor xax
            Text = "8 Ball Pool - Game";
            ClientSize = gameClientSize;
            CenterToScreen();
            ResetGame();
            currentState = GameState.Playing;
            Invalidate();
        }

        private void SetupTable()
        {
            // Sexani artaqin, nerqin dashti ev gnderi gci chaper@
            tableOuter = new RectangleF(85, 96, 945, 535);
            float rail = 42f;
            tableFelt = new RectangleF(tableOuter.X + rail, tableOuter.Y + rail, tableOuter.Width - rail * 2, tableOuter.Height - rail * 2);
            ballTrackRect = new RectangleF(1055, 165, 42, 466);

            // 6 luzeri irakan texer@՝ bortikneri ev ankyunneri mej, och te dashti vra
            pockets.Clear();
            float cornerOff = 4f;
            float sideOff = 17f;
            pockets.AddRange(new[]
            {
                new PointF(tableFelt.Left - cornerOff, tableFelt.Top - cornerOff),
                new PointF(tableFelt.Left + tableFelt.Width / 2f, tableFelt.Top - sideOff),
                new PointF(tableFelt.Right + cornerOff, tableFelt.Top - cornerOff),
                new PointF(tableFelt.Left - cornerOff, tableFelt.Bottom + cornerOff),
                new PointF(tableFelt.Left + tableFelt.Width / 2f, tableFelt.Bottom + sideOff),
                new PointF(tableFelt.Right + cornerOff, tableFelt.Bottom + cornerOff)
            });
        }

        private void ResetGame()
        {
            // Amen inch berum e skzbnakan vichakin nor xaxi hamar
            balls.Clear();
            currentPlayer = 1;
            player1Group = player2Group = BallGroup.None;
            ballsMoving = ballInHand = validPotThisTurn = foulThisTurn = gameOver = isPullingCue = false;
            pullPower = targetPullPower = aimAngle = targetAimAngle = 0f;
            pocketCounter = 0;
            bannerTitle = bannerSubtitle = "";
            turnTimeRemaining = MaxTurnSeconds;
            lastTickTime = DateTime.Now;

            // Spitak gndi (bitoki) stexcum
            balls.Add(new Ball
            {
                Number = 0,
                X = tableFelt.Left + tableFelt.Width * 0.25f,
                Y = tableFelt.Top + tableFelt.Height * 0.5f,
                Radius = ballRadius,
                Color = Color.FromArgb(248, 248, 245),
                IsCue = true
            });

            // Gnderi guyneri cucak
            Color[] palette =
            {
                Color.FromArgb(245, 192, 24), Color.FromArgb(26, 98, 218), Color.FromArgb(224, 42, 42),
                Color.FromArgb(124, 44, 184), Color.FromArgb(242, 108, 22), Color.FromArgb(24, 152, 72), Color.FromArgb(148, 28, 42)
            };

            // 15 gnderi dasavorutyun@ erankyunov
            int[] rackNumbers = { 1, 9, 2, 10, 8, 3, 11, 4, 12, 5, 13, 6, 14, 7, 15 };
            float startX = tableFelt.Left + tableFelt.Width * 0.72f, startY = tableFelt.Top + tableFelt.Height * 0.5f;
            float spacingX = ballRadius * 1.76f, spacingY = ballRadius * 2.04f;

            int idx = 0;
            for (int col = 0; col < 5; col++)
                for (int row = 0; row <= col; row++)
                {
                    int num = rackNumbers[idx++];
                    bool isEight = num == 8;
                    balls.Add(new Ball
                    {
                        Number = num,
                        X = startX + col * spacingX,
                        Y = startY - (col * spacingY) / 2f + row * spacingY,
                        Radius = ballRadius,
                        Color = isEight ? Color.FromArgb(24, 26, 30) : palette[(num - 1) % 7],
                        IsStriped = num > 8,
                        IsEight = isEight
                    });
                }

            Invalidate();
        }

        private void GameLoop(object sender, EventArgs e)
        {
            // Hashvum e ancac jamanak@ taymeri hamar
            DateTime now = DateTime.Now;
            float elapsed = Math.Min(0.1f, (float)(now - lastTickTime).TotalSeconds);
            lastTickTime = now;

            if (currentState != GameState.Playing || gameOver) return;

            if (ballsMoving)
            {
                // Fizikayi chshtutyan hamar kadr@ bajanum enq 6 entaqayleri
                float dt = 1f / 6f;
                for (int step = 0; step < 6; step++)
                {
                    foreach (var b in balls) if (!b.Pocketed) { b.X += b.Vx * dt; b.Y += b.Vy * dt; }
                    CheckPockets();
                    ResolveWallCollisions();
                    ResolveBallCollisions();
                }

                // Shpman uji kirarum ev stugum՝ ardyoq bolor gnder@ kangnel en
                ApplyFriction();
                if (!balls.Any(b => !b.Pocketed && (Math.Abs(b.Vx) > 0.01f || Math.Abs(b.Vy) > 0.01f)))
                {
                    ballsMoving = false;
                    EndTurn();
                }
            }
            else
            {
                // Qayli jamanak@ nvazum e minchev 0
                turnTimeRemaining -= elapsed;
                if (turnTimeRemaining <= 0f)
                {
                    turnTimeRemaining = MaxTurnSeconds;
                    HandleTurnTimeout();
                }

                // Sahun nshan brnelu ev harvaci ujin hamakarg
                if (!ballInHand)
                {
                    float angleDiff = NormalizeAngle(targetAimAngle - aimAngle);
                    if (Math.Abs(angleDiff) > 0.00005f) aimAngle = NormalizeAngle(aimAngle + angleDiff * 0.28f);
                    float powerDiff = targetPullPower - pullPower;
                    if (Math.Abs(powerDiff) > 0.0005f) pullPower += powerDiff * 0.35f;
                }
            }

            Invalidate();
        }

        private void HandleTurnTimeout()
        {
            // Jamanak@ verjanalis qayln ancnum e myus xaxacoxin
            isPullingCue = validPotThisTurn = foulThisTurn = false;
            targetPullPower = pullPower = 0f;
            Ball cue = balls.First(b => b.IsCue);
            if (cue.Pocketed) { cue.Pocketed = false; cue.Vx = cue.Vy = 0; PlaceCueBallDefault(cue); }
            ballInHand = true;
            currentPlayer = currentPlayer == 1 ? 2 : 1;
            turnTimeRemaining = MaxTurnSeconds;
            SnapAimToMouse();
        }

        private float NormalizeAngle(float a)
        {
            // Ankyun@ pahum e -Pi-ic +Pi mijakayqum
            while (a > (float)Math.PI) a -= (float)(Math.PI * 2);
            while (a < -(float)Math.PI) a += (float)(Math.PI * 2);
            return a;
        }

        private void ApplyFriction()
        {
            // Shpman uz@ dandaxecnum e gnder@ minchev kangnen
            foreach (var b in balls)
            {
                if (b.Pocketed) continue;
                b.Vx *= 0.986f;
                b.Vy *= 0.986f;
                if (Math.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy) < 0.06f) b.Vx = b.Vy = 0;
            }
        }

        private bool IsNearPocketMouth(float x, float y)
        {
            // Stugum e՝ ardyoq gund@ gtnvum e luzi bac masi mot, vor bortik@ chandradardzni nran
            foreach (var p in pockets)
            {
                float dx = x - p.X, dy = y - p.Y;
                if (dx * dx + dy * dy < (pocketDrawRadius + 10f) * (pocketDrawRadius + 10f))
                    return true;
            }
            return false;
        }

        private void ResolveWallCollisions()
        {
            // Sexani pateric gnderi andradardzum@ (bac toxnelov luzeri beranner@)
            const float r = 0.85f;
            foreach (var b in balls)
            {
                if (b.Pocketed || IsNearPocketMouth(b.X, b.Y)) continue;
                if (b.X - b.Radius < tableFelt.Left) { b.X = tableFelt.Left + b.Radius; b.Vx = -b.Vx * r; }
                else if (b.X + b.Radius > tableFelt.Right) { b.X = tableFelt.Right - b.Radius; b.Vx = -b.Vx * r; }
                if (b.Y - b.Radius < tableFelt.Top) { b.Y = tableFelt.Top + b.Radius; b.Vy = -b.Vy * r; }
                else if (b.Y + b.Radius > tableFelt.Bottom) { b.Y = tableFelt.Bottom - b.Radius; b.Vy = -b.Vy * r; }
            }
        }

        private void ResolveBallCollisions()
        {
            // Gnderi mimyanc baxman fizika
            const float restitution = 0.95f;
            for (int i = 0; i < balls.Count; i++)
            {
                if (balls[i].Pocketed) continue;
                for (int j = i + 1; j < balls.Count; j++)
                {
                    if (balls[j].Pocketed) continue;
                    Ball b1 = balls[i], b2 = balls[j];
                    float dx = b2.X - b1.X, dy = b2.Y - b1.Y;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy), minDist = b1.Radius + b2.Radius;

                    if (dist < minDist && dist > 0.0001f)
                    {
                        float nx = dx / dist, ny = dy / dist, overlap = (minDist - dist) * 0.5f;
                        b1.X -= nx * overlap; b1.Y -= ny * overlap;
                        b2.X += nx * overlap; b2.Y += ny * overlap;

                        float velAlongNormal = (b2.Vx - b1.Vx) * nx + (b2.Vy - b1.Vy) * ny;
                        if (velAlongNormal < 0)
                        {
                            float imp = -(1f + restitution) * velAlongNormal * 0.5f;
                            b1.Vx -= imp * nx; b1.Vy -= imp * ny;
                            b2.Vx += imp * nx; b2.Vy += imp * ny;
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
                    float dx = b.X - p.X, dy = b.Y - p.Y;
                    if (Math.Sqrt(dx * dx + dy * dy) >= pocketRadius + 6f) continue;

                    b.Pocketed = true;
                    b.PocketOrder = ++pocketCounter;
                    b.Vx = b.Vy = 0;

                    if (b.IsCue) foulThisTurn = true; // Spitak gund@ @nkav - fol
                    else if (b.IsEight)
                    {
                        // Sev 8-rd gund@ @nkav - xaxn avartvum e
                        gameOver = true;
                        BallGroup active = currentPlayer == 1 ? player1Group : player2Group;
                        int left = active == BallGroup.None ? 7 : balls.Count(x => !x.Pocketed && !x.IsCue && !x.IsEight &&
                            ((active == BallGroup.Solids && !x.IsStriped) || (active == BallGroup.Stripes && x.IsStriped)));

                        if (left == 0 && !foulThisTurn) { bannerTitle = $"ИГРОК {currentPlayer} ПОБЕДИЛ!"; bannerSubtitle = "8-й шар забит по правилам"; }
                        else { bannerTitle = $"ИГРОК {(currentPlayer == 1 ? 2 : 1)} ПОБЕДИЛ!"; bannerSubtitle = foulThisTurn ? "Фол на 8-м шаре" : "8-й шар забит раньше времени"; }
                    }
                    else if (player1Group == BallGroup.None)
                    {
                        // Arajin xpac gndov voroshvum en xaxacoxneri xmber@
                        BallGroup g1 = b.IsStriped ? BallGroup.Stripes : BallGroup.Solids;
                        BallGroup g2 = b.IsStriped ? BallGroup.Solids : BallGroup.Stripes;
                        player1Group = currentPlayer == 1 ? g1 : g2;
                        player2Group = currentPlayer == 1 ? g2 : g1;
                        validPotThisTurn = true;
                    }
                    else
                    {
                        // Stugum enq ardyoq xpac e ir xmbi gund@
                        BallGroup cg = currentPlayer == 1 ? player1Group : player2Group;
                        if ((cg == BallGroup.Solids && !b.IsStriped) || (cg == BallGroup.Stripes && b.IsStriped))
                            validPotThisTurn = true;
                    }
                    break;
                }
            }
        }

        private void EndTurn()
        {
            // Qayli avart ev ancum myus xaxacoxin kam folov dzerqum bitok
            if (gameOver) return;
            if (foulThisTurn)
            {
                Ball cue = balls.First(b => b.IsCue);
                cue.Pocketed = false;
                cue.Vx = cue.Vy = 0;
                PlaceCueBallDefault(cue);
                ballInHand = true;
                currentPlayer = currentPlayer == 1 ? 2 : 1;
            }
            else if (!validPotThisTurn) currentPlayer = currentPlayer == 1 ? 2 : 1;

            validPotThisTurn = foulThisTurn = false;
            turnTimeRemaining = MaxTurnSeconds;
            SnapAimToMouse();
        }

        private void PlaceCueBallDefault(Ball cue)
        {
            // Bitok@ texadrum e sexani dzax masum azat texum
            float baseX = tableFelt.Left + tableFelt.Width * 0.25f, baseY = tableFelt.Top + tableFelt.Height * 0.5f;
            for (float off = 0; off < 160; off += 15)
                foreach (float s in new[] { 1f, -1f })
                    if (IsValidCuePosition(baseX, baseY + off * s, cue.Radius)) { cue.X = baseX; cue.Y = baseY + off * s; return; }
            cue.X = baseX; cue.Y = baseY;
        }

        // Stugum e՝ ardyoq bitok@ chi kpnum urish gnderi kam paterin
        private bool IsValidCuePosition(float x, float y, float r) =>
            x >= tableFelt.Left + r && x <= tableFelt.Right - r && y >= tableFelt.Top + r && y <= tableFelt.Bottom - r &&
            !balls.Any(b => !b.IsCue && !b.Pocketed && Math.Sqrt(Math.Pow(b.X - x, 2) + Math.Pow(b.Y - y, 2)) < r + b.Radius + 1f);

        private void SnapAimToMouse()
        {
            // Kiy@ anmijapes uxvum e depi mkniki kordinatner@
            Ball cue = balls.First(b => b.IsCue);
            if (cue.Pocketed) return;
            float dx = lastMousePos.X - cue.X, dy = lastMousePos.Y - cue.Y;
            if (Math.Abs(dx) > 0.1f || Math.Abs(dy) > 0.1f) aimAngle = targetAimAngle = (float)Math.Atan2(dy, dx);
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            // Esc stexn@ bacum kam pakum e pauzan ev kanonner@
            if (e.KeyCode != Keys.Escape) return;
            if (currentState == GameState.Playing) { isPullingCue = false; targetPullPower = pullPower = 0f; currentState = GameState.Paused; }
            else if (currentState == GameState.Paused) { lastTickTime = DateTime.Now; currentState = GameState.Playing; }
            else if (currentState == GameState.Rules) currentState = GameState.MainMenu;
            Invalidate();
        }

        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            // Mkniki seghmman mshakum@՝ kaxvac xaxi vichakic
            lastMousePos = e.Location;
            if (currentState == GameState.MainMenu)
            {
                if (e.Button != MouseButtons.Left) return;
                if (mainPlayBtnRect.Contains(e.Location)) SwitchToGameMode();
                else if (mainRulesBtnRect.Contains(e.Location)) { currentState = GameState.Rules; Invalidate(); }
                else if (mainExitBtnRect.Contains(e.Location)) Application.Exit();
                return;
            }
            if (currentState == GameState.Rules)
            {
                if (e.Button == MouseButtons.Left && rulesBackBtnRect.Contains(e.Location)) { currentState = GameState.MainMenu; Invalidate(); }
                return;
            }
            if (currentState == GameState.Paused)
            {
                if (e.Button != MouseButtons.Left) return;
                if (pauseResumeBtnRect.Contains(e.Location) || menuBtnRect.Contains(e.Location)) { lastTickTime = DateTime.Now; currentState = GameState.Playing; Invalidate(); }
                else if (pauseRestartBtnRect.Contains(e.Location)) { ResetGame(); currentState = GameState.Playing; Invalidate(); }
                else if (pauseToMenuBtnRect.Contains(e.Location)) SwitchToMenuMode();
                return;
            }

            // Aj klik@ chexarkum e harvac@
            if (e.Button == MouseButtons.Right && isPullingCue) { isPullingCue = false; targetPullPower = 0f; return; }
            if (e.Button != MouseButtons.Left) return;
            // Verevi kochakner@ (pauza ev nor xax)
            if (menuBtnRect.Contains(e.Location)) { isPullingCue = false; targetPullPower = pullPower = 0f; currentState = GameState.Paused; Invalidate(); return; }
            if (restartBtnRect.Contains(e.Location)) { ResetGame(); return; }
            if (ballsMoving || gameOver) return;

            // Bitok@ sexanin dnelu hstakecum
            if (ballInHand)
            {
                Ball cue = balls.First(b => b.IsCue);
                if (IsValidCuePosition(cue.X, cue.Y, cue.Radius)) { ballInHand = false; SnapAimToMouse(); Invalidate(); }
                return;
            }

            isPullingCue = true;
            pullStartPos = e.Location;
            targetPullPower = pullPower = 0f;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            // Mkniki sharjum@՝ kochakneri hover, bitoki texapoxum kam nshan brnel
            lastMousePos = e.Location;
            if (currentState != GameState.Playing) { Invalidate(); return; }

            if (ballInHand && !ballsMoving && !gameOver)
            {
                Ball cue = balls.First(b => b.IsCue);
                float cx = Math.Max(tableFelt.Left + cue.Radius, Math.Min(tableFelt.Right - cue.Radius, e.X));
                float cy = Math.Max(tableFelt.Top + cue.Radius, Math.Min(tableFelt.Bottom - cue.Radius, e.Y));
                if (IsValidCuePosition(cx, cy, cue.Radius)) { cue.X = cx; cue.Y = cy; }
                Invalidate();
                return;
            }

            if (ballsMoving || gameOver) return;

            if (isPullingCue)
            {
                // Kiy@ het qashelov hashvum enq harvaci uj@
                float proj = (e.X - pullStartPos.X) * -(float)Math.Cos(aimAngle) + (e.Y - pullStartPos.Y) * -(float)Math.Sin(aimAngle);
                targetPullPower = Math.Max(0f, Math.Min(MaxPullBackPixels, proj)) / MaxPullBackPixels;
            }
            else
            {
                // Nshani ankyan hashvark@ (Shift-ov aveli dandax ev chshgrit)
                Ball cue = balls.First(b => b.IsCue);
                float dx = e.X - cue.X, dy = e.Y - cue.Y;
                if (!cue.Pocketed && dx * dx + dy * dy > 4f)
                {
                    float na = (float)Math.Atan2(dy, dx);
                    targetAimAngle = (ModifierKeys & Keys.Shift) == Keys.Shift ? NormalizeAngle(targetAimAngle + NormalizeAngle(na - targetAimAngle) * 0.18f) : na;
                }
            }
        }

        private void OnMouseUp(object sender, MouseEventArgs e)
        {
            // Mkniki kochak@ bac toxnelis katarel harvac@ spitak gndin
            if (currentState != GameState.Playing || e.Button != MouseButtons.Left || !isPullingCue) return;
            isPullingCue = false;
            if (targetPullPower > 0.04f)
            {
                Ball cue = balls.First(b => b.IsCue);
                float speed = targetPullPower * MaxShotSpeed;
                cue.Vx = (float)Math.Cos(aimAngle) * speed;
                cue.Vy = (float)Math.Sin(aimAngle) * speed;
                ballsMoving = true;
                validPotThisTurn = foulThisTurn = false;
            }
            targetPullPower = pullPower = 0f;
            Invalidate();
        }

        private void OnMouseWheel(object sender, MouseEventArgs e)
        {
            // Mkniki anivov kiy@ chshgrit pttum enq
            if (currentState != GameState.Playing || ballsMoving || gameOver || ballInHand || isPullingCue) return;
            float step = (ModifierKeys & Keys.Shift) == Keys.Shift ? 0.0012f : 0.0045f;
            targetAimAngle = NormalizeAngle(targetAimAngle + (e.Delta > 0 ? -step : step));
        }

        private void OnPaint(object sender, PaintEventArgs e)
        {
            // Himnakan nkarman funkcia
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            // Foni gradient@
            using (var bg = new LinearGradientBrush(ClientRectangle, Color.FromArgb(18, 28, 46), Color.FromArgb(10, 16, 28), LinearGradientMode.Vertical))
                g.FillRectangle(bg, ClientRectangle);

            if (currentState == GameState.MainMenu) { DrawMainMenuScreen(g); return; }
            if (currentState == GameState.Rules) { DrawRulesScreen(g); return; }

            // Xaxi bolor elementneri nkarum@
            DrawTopHUD(g);
            DrawBallReturnTrack(g);
            DrawTable(g);
            DrawBalls(g);

            // Nshan brnelu gcer@ kam bitoki dexin shrjanak@
            if (!ballsMoving && !gameOver && currentState == GameState.Playing)
            {
                if (ballInHand)
                {
                    Ball cue = balls.First(b => b.IsCue);
                    using (var rp = new Pen(Color.FromArgb(255, 220, 80), 2.2f) { DashStyle = DashStyle.Dash })
                        g.DrawEllipse(rp, cue.X - cue.Radius - 5, cue.Y - cue.Radius - 5, (cue.Radius + 5) * 2, (cue.Radius + 5) * 2);
                }
                else DrawAimingSystem(g);
            }

            if (gameOver) DrawGameOverBanner(g);
            if (currentState == GameState.Paused) DrawPauseOverlay(g);
        }

        // Teqst@ kentronum drnox ojandak funkcia
        private StringFormat CenterSf() => new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        private void DrawMainMenuScreen(Graphics g)
        {
            // Glxavor menyui shrjanak@, 8-rd gndi logotip@ ev kochakner@
            using (var fp = CreateRoundedRect(new Rectangle(18, 18, ClientSize.Width - 36, ClientSize.Height - 36), 20))
            using (var pen = new Pen(Color.FromArgb(130, 235, 188, 62), 1.8f))
                g.DrawPath(pen, fp);

            Rectangle badge = new Rectangle(228, 48, 64, 64), inner = new Rectangle(243, 63, 34, 34);
            using (var ec = new SolidBrush(Color.FromArgb(22, 24, 30)))
            using (var er = new Pen(Color.Gold, 2.8f))
            using (var ef = new Font("Segoe UI", 18, FontStyle.Bold))
            using (var sf = CenterSf())
            {
                g.FillEllipse(ec, badge); g.DrawEllipse(er, badge);
                g.FillEllipse(Brushes.White, inner);
                g.DrawString("8", ef, Brushes.Black, inner, sf);
            }

            using (var tf = new Font("Segoe UI", 24, FontStyle.Bold))
            using (var sf = new Font("Segoe UI", 10, FontStyle.Bold))
            using (var csf = CenterSf())
            {
                g.DrawString("8 BALL POOL", tf, Brushes.White, new RectangleF(0, 122, ClientSize.Width, 42), csf);
                g.DrawString("DESKTOP EDITION", sf, Brushes.Gold, new RectangleF(0, 162, ClientSize.Width, 24), csf);
            }

            DrawMenuButton(g, mainPlayBtnRect, "ИГРАТЬ ВДВОЕМ", Color.FromArgb(46, 178, 76), Color.FromArgb(28, 126, 48));
            DrawMenuButton(g, mainRulesBtnRect, "ПРАВИЛА", Color.FromArgb(42, 120, 208), Color.FromArgb(26, 78, 148));
            DrawMenuButton(g, mainExitBtnRect, "ВЫХОД", Color.FromArgb(185, 52, 52), Color.FromArgb(130, 32, 32));
        }

        private void DrawRulesScreen(Graphics g)
        {
            // Kanonneri ev karavarman ej@
            using (var fp = CreateRoundedRect(new Rectangle(18, 18, ClientSize.Width - 36, ClientSize.Height - 36), 20))
            using (var pen = new Pen(Color.FromArgb(130, 115, 175, 245), 1.8f))
                g.DrawPath(pen, fp);

            using (var hf = new Font("Segoe UI", 17, FontStyle.Bold))
            using (var sf = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (var bf = new Font("Segoe UI", 9.3f))
            using (var csf = CenterSf())
            {
                g.DrawString("ПРАВИЛА И УПРАВЛЕНИЕ", hf, Brushes.Gold, new RectangleF(0, 38, ClientSize.Width, 34), csf);
                string[] lines =
                {
                    "• Два игрока ходят по очереди. Первый шар выбирает",
                    "  группу: сплошные (1–7) или полосатые (9–15).",
                    "• На каждый удар даётся 30 секунд.",
                    "• Забитие белого битка — фол (биток в руке соперника).",
                    "• Чёрный 8-й шар забивается только последним."
                };
                string[] controls =
                {
                    "• Мышь — наведение (Колёсико / Shift — точно).",
                    "• Зажать ЛКМ и оттянуть — сила удара, отпустить — удар.",
                    "• ПКМ при оттяжке — отмена. Esc — пауза."
                };

                float y = 86;
                g.DrawString("Правила (8-Ball):", sf, Brushes.LightSkyBlue, 44, y); y += 24;
                foreach (var l in lines) { g.DrawString(l, bf, Brushes.WhiteSmoke, 44, y); y += l.StartsWith("  ") ? 24 : 22; }
                y += 10;
                g.DrawString("Управление:", sf, Brushes.LightSkyBlue, 44, y); y += 24;
                foreach (var c in controls) { g.DrawString(c, bf, Brushes.WhiteSmoke, 44, y); y += 22; }
            }

            DrawMenuButton(g, rulesBackBtnRect, "НАЗАД В МЕНЮ", Color.FromArgb(46, 178, 76), Color.FromArgb(28, 126, 48));
        }

        private void DrawPauseOverlay(Graphics g)
        {
            // Pauzayi mtnacvac fon@, qart@ ev kochakner@
            using (var dim = new SolidBrush(Color.FromArgb(175, 8, 12, 22))) g.FillRectangle(dim, ClientRectangle);
            Rectangle card = new Rectangle(390, 195, 380, 295);
            using (var cp = CreateRoundedRect(card, 18))
            using (var bg = new LinearGradientBrush(card, Color.FromArgb(245, 22, 34, 54), Color.FromArgb(245, 14, 22, 36), LinearGradientMode.Vertical))
            using (var br = new Pen(Color.FromArgb(235, 188, 62), 2.2f))
            { g.FillPath(bg, cp); g.DrawPath(br, cp); }

            using (var tf = new Font("Segoe UI", 18, FontStyle.Bold))
            using (var sf = new Font("Segoe UI", 9.5f))
            using (var csf = CenterSf())
            {
                g.DrawString("ПАУЗА", tf, Brushes.White, new RectangleF(card.X, card.Y + 18, card.Width, 36), csf);
                g.DrawString("Игра приостановлена", sf, Brushes.LightSteelBlue, new RectangleF(card.X, card.Y + 52, card.Width, 22), csf);
            }

            DrawMenuButton(g, pauseResumeBtnRect, "ПРОДОЛЖИТЬ", Color.FromArgb(46, 178, 76), Color.FromArgb(28, 126, 48));
            DrawMenuButton(g, pauseRestartBtnRect, "НОВАЯ ИГРА", Color.FromArgb(42, 120, 208), Color.FromArgb(26, 78, 148));
            DrawMenuButton(g, pauseToMenuBtnRect, "ВЫЙТИ В МЕНЮ", Color.FromArgb(185, 52, 52), Color.FromArgb(130, 32, 32));
        }

        private void DrawMenuButton(Graphics g, Rectangle rect, string text, Color top, Color bottom)
        {
            // Menyui kochakneri universal nkarum@ hover efektov
            bool h = rect.Contains(lastMousePos);
            using (var path = CreateRoundedRect(rect, 12))
            using (var bg = new LinearGradientBrush(rect, h ? ControlPaint.Light(top, 0.15f) : top, h ? ControlPaint.Light(bottom, 0.15f) : bottom, LinearGradientMode.Vertical))
            using (var border = new Pen(h ? Color.White : Color.FromArgb(140, 255, 255, 255), h ? 2f : 1.2f))
            using (var font = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var csf = CenterSf())
            {
                g.FillPath(bg, path); g.DrawPath(border, path);
                g.DrawString(text, font, Brushes.White, rect, csf);
            }
        }

        private void DrawGlossButton3D(Graphics g, Rectangle rect, Color top, Color bottom, Color lipColor, Color rimColor)
        {
            // Mobil 8 Ball Pool oji 3D paylun kochaki himq@
            bool h = rect.Contains(lastMousePos) && currentState == GameState.Playing;
            Color c1 = h ? ControlPaint.Light(top, 0.16f) : top;
            Color c2 = h ? ControlPaint.Light(bottom, 0.12f) : bottom;

            using (var lipPath = CreateRoundedRect(new RectangleF(rect.X, rect.Y + 3, rect.Width, rect.Height), 10f))
            using (var lipBrush = new SolidBrush(lipColor))
                g.FillPath(lipBrush, lipPath);

            using (var facePath = CreateRoundedRect(rect, 10f))
            using (var bg = new LinearGradientBrush(rect, c1, c2, LinearGradientMode.Vertical))
            using (var rim = new Pen(h ? Color.White : rimColor, h ? 1.8f : 1.3f))
            {
                g.FillPath(bg, facePath);
                using (var glossPath = CreateRoundedRect(new RectangleF(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height * 0.44f), 8f))
                using (var glossBrush = new LinearGradientBrush(new RectangleF(rect.X, rect.Y + 2, rect.Width, rect.Height * 0.44f), Color.FromArgb(95, 255, 255, 255), Color.FromArgb(8, 255, 255, 255), LinearGradientMode.Vertical))
                    g.FillPath(glossBrush, glossPath);
                g.DrawPath(rim, facePath);
            }
        }

        private void DrawTopHUD(Graphics g)
        {
            // Verevi paneli foni gradient@, nerqi metallakan gic@ ev stver@
            Rectangle barRect = new Rectangle(0, 0, ClientSize.Width, 82);
            using (var barBg = new LinearGradientBrush(barRect, Color.FromArgb(24, 36, 56), Color.FromArgb(11, 17, 29), LinearGradientMode.Vertical))
                g.FillRectangle(barBg, barRect);
            using (var barLine = new Pen(Color.FromArgb(95, 118, 152, 200), 1.4f))
                g.DrawLine(barLine, 0, 81, ClientSize.Width, 81);
            using (var dropShadow = new LinearGradientBrush(new Rectangle(0, 82, ClientSize.Width, 8), Color.FromArgb(115, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), LinearGradientMode.Vertical))
                g.FillRectangle(dropShadow, 0, 82, ClientSize.Width, 8);

            // Dzax kanach 3D menyui/pauzayi kochak@
            DrawGlossButton3D(g, menuBtnRect, Color.FromArgb(72, 214, 96), Color.FromArgb(28, 146, 52), Color.FromArgb(16, 86, 30), Color.FromArgb(158, 248, 172));
            using (var lineShadow = new Pen(Color.FromArgb(90, 0, 0, 0), 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var linePen = new Pen(Color.White, 2.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                for (int i = 0; i < 3; i++)
                {
                    float ly = menuBtnRect.Y + 14 + i * 9;
                    g.DrawLine(lineShadow, menuBtnRect.X + 12, ly + 1.2f, menuBtnRect.Right - 12, ly + 1.2f);
                    g.DrawLine(linePen, menuBtnRect.X + 12, ly, menuBtnRect.Right - 12, ly);
                }

            // Erku xaxacoxneri blokner@՝ hstak havasaracvac sexani kentronin (X = 558)
            DrawPlayerHUDBlock(g, 1, 112, true, currentPlayer == 1 && !gameOver, player1Group);
            DrawPlayerHUDBlock(g, 2, 694, false, currentPlayer == 2 && !gameOver, player2Group);

            // Kentronakan voskeguyn 8-Ball emblem@
            Rectangle cb = new Rectangle(512, 8, 92, 66);
            using (var cbShadow = CreateRoundedRect(new RectangleF(cb.X, cb.Y + 3, cb.Width, cb.Height), 12f))
            using (var shBrush = new SolidBrush(Color.FromArgb(130, 0, 0, 0)))
                g.FillPath(shBrush, cbShadow);
            using (var cp = CreateRoundedRect(cb, 12f))
            using (var cbg = new LinearGradientBrush(cb, Color.FromArgb(34, 44, 62), Color.FromArgb(16, 22, 34), LinearGradientMode.Vertical))
            using (var cBorder = new Pen(Color.FromArgb(236, 192, 68), 2f))
            {
                g.FillPath(cbg, cp);
                using (var cGloss = CreateRoundedRect(new RectangleF(cb.X + 2, cb.Y + 2, cb.Width - 4, 24), 10f))
                using (var cgBrush = new LinearGradientBrush(new RectangleF(cb.X, cb.Y + 2, cb.Width, 24), Color.FromArgb(46, 255, 232, 160), Color.FromArgb(0, 255, 232, 160), LinearGradientMode.Vertical))
                    g.FillPath(cgBrush, cGloss);
                g.DrawPath(cBorder, cp);
            }

            // Kentroni 8-rd poqr gndak@ ev makagrutyun@
            RectangleF miniEight = new RectangleF(cb.X + cb.Width / 2f - 11.5f, cb.Y + 6f, 23f, 23f);
            using (var eb = new SolidBrush(Color.FromArgb(18, 20, 26)))
            using (var er = new Pen(Color.FromArgb(232, 190, 74), 1.4f))
            using (var eSpec = new SolidBrush(Color.FromArgb(135, 255, 255, 255)))
            using (var ef = new Font("Segoe UI", 6.5f, FontStyle.Bold))
            using (var mf = new Font("Segoe UI", 8.2f, FontStyle.Bold))
            using (var sf = new Font("Segoe UI", 6.6f, FontStyle.Bold))
            using (var csf = CenterSf())
            {
                g.FillEllipse(eb, miniEight); g.DrawEllipse(er, miniEight);
                g.FillEllipse(Brushes.White, miniEight.X + 6f, miniEight.Y + 6f, 11f, 11f);
                g.DrawString("8", ef, Brushes.Black, miniEight, csf);
                g.FillEllipse(eSpec, miniEight.X + 4.5f, miniEight.Y + 3f, 7f, 4f);
                g.DrawString("8-BALL", mf, Brushes.Gold, new RectangleF(cb.X, cb.Y + 31, cb.Width, 16), csf);
                g.DrawString("2 PLAYERS", sf, Brushes.LightSteelBlue, new RectangleF(cb.X, cb.Y + 47, cb.Width, 14), csf);
            }

            // Aj kapuyt 3D nor xaxi kochak@ (NEW MATCH)
            DrawGlossButton3D(g, restartBtnRect, Color.FromArgb(56, 142, 236), Color.FromArgb(24, 82, 170), Color.FromArgb(14, 48, 108), Color.FromArgb(135, 196, 255));
            using (var arcPen = new Pen(Color.White, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            using (var rf = new Font("Segoe UI", 7.2f, FontStyle.Bold))
            using (var csf = CenterSf())
            {
                float ix = restartBtnRect.X + 12f, iy = restartBtnRect.Y + 16f;
                g.DrawArc(arcPen, ix, iy, 14f, 14f, 40f, 275f);
                g.FillPolygon(Brushes.White, new[] { new PointF(ix + 11.5f, iy + 0.5f), new PointF(ix + 16f, iy + 5.5f), new PointF(ix + 9f, iy + 7f) });
                g.DrawString("NEW\nMATCH", rf, Brushes.White, new RectangleF(restartBtnRect.X + 29, restartBtnRect.Y + 1, 56, restartBtnRect.Height - 2), csf);
            }
        }

        private void DrawPlayerHUDBlock(Graphics g, int playerNum, int startX, bool leftAligned, bool isActive, BallGroup group)
        {
            // Xaxacoxi blok@՝ avatar, anvan panel, kargavichaki nish, gnderi takardak ev astx-beyj
            const int avatarSize = 62, barWidth = 310;
            Rectangle avatarRect = new Rectangle(leftAligned ? startX + barWidth + 12 : startX - 12 - avatarSize, 10, avatarSize, avatarSize);

            // Taymeri guyn@ kanachic poxvum e dexin, apa karmir
            float frac = Math.Max(0f, Math.Min(1f, turnTimeRemaining / MaxTurnSeconds));
            Color tc = frac > 0.5f
                ? Color.FromArgb((int)(65 + 180 * (1f - frac) * 2f), (int)(225 - 20 * (1f - frac) * 2f), (int)(90 - 50 * (1f - frac) * 2f))
                : Color.FromArgb((int)(245 - 10 * (0.5f - frac) * 2f), (int)(205 - 153 * (0.5f - frac) * 2f), (int)(40 + 12 * (0.5f - frac) * 2f));
            Color ringColor = ballsMoving ? Color.FromArgb(72, 224, 96) : tc;

            // Anvan metallakan verin panel@
            Rectangle nameBar = new Rectangle(startX, 14, barWidth, 25);
            using (var nbPath = CreateRoundedRect(nameBar, 7f))
            using (var nbBg = new LinearGradientBrush(nameBar, Color.FromArgb(46, 62, 88), Color.FromArgb(22, 31, 48), LinearGradientMode.Vertical))
            using (var nbBorder = new Pen(isActive ? Color.FromArgb(140, ringColor.R, ringColor.G, ringColor.B) : Color.FromArgb(76, 98, 130), isActive ? 1.5f : 1.1f))
            {
                g.FillPath(nbBg, nbPath);
                using (var sheen = CreateRoundedRect(new RectangleF(nameBar.X + 1, nameBar.Y + 1, nameBar.Width - 2, 11), 6f))
                using (var shBr = new SolidBrush(Color.FromArgb(26, 255, 255, 255)))
                    g.FillPath(shBr, sheen);
                g.DrawPath(nbBorder, nbPath);
            }

            // Xaxacoxi anvan ev jamanaki / kargavichaki teqst@
            int sec = Math.Max(0, (int)Math.Ceiling(turnTimeRemaining));
            string status = isActive ? (ballsMoving ? "SHOT..." : (ballInHand ? $"BALL IN HAND ({sec}s)" : $"YOUR TURN ({sec}s)")) : "WAITING";
            using (var nf = new Font("Segoe UI", 9.6f, FontStyle.Bold))
            using (var sfFont = new Font("Segoe UI", 6.8f, FontStyle.Bold))
            using (var csf = CenterSf())
            {
                Rectangle statusPill = new Rectangle(leftAligned ? nameBar.Right - 134 : nameBar.X + 6, nameBar.Y + 3, 128, 19);
                using (var spPath = CreateRoundedRect(statusPill, 6f))
                using (var spBg = new SolidBrush(isActive ? Color.FromArgb(52, ringColor.R, ringColor.G, ringColor.B) : Color.FromArgb(40, 14, 20, 32)))
                using (var spBorder = new Pen(isActive ? Color.FromArgb(190, ringColor.R, ringColor.G, ringColor.B) : Color.FromArgb(60, 120, 140, 170), 1f))
                using (var stBrush = new SolidBrush(isActive ? ringColor : Color.FromArgb(150, 172, 202)))
                {
                    g.FillPath(spBg, spPath); g.DrawPath(spBorder, spPath);
                    g.DrawString(status, sfFont, stBrush, statusPill, csf);
                }

                using (var nameSf = new StringFormat { Alignment = leftAligned ? StringAlignment.Near : StringAlignment.Far, LineAlignment = StringAlignment.Center })
                {
                    RectangleF nameRect = leftAligned ? new RectangleF(nameBar.X + 20, nameBar.Y, 152, nameBar.Height) : new RectangleF(nameBar.X + 138, nameBar.Y, 152, nameBar.Height);
                    g.DrawString($"Player {playerNum}", nf, Brushes.White, nameRect, nameSf);
                }
            }

            // Mnacac gnderi takardak@՝ xore inset gicov
            Rectangle trayRect = new Rectangle(startX, 43, barWidth, 29);
            using (var tp = CreateRoundedRect(trayRect, 14f))
            using (var tbg = new LinearGradientBrush(trayRect, Color.FromArgb(8, 12, 20), Color.FromArgb(18, 26, 40), LinearGradientMode.Vertical))
            using (var tbr = new Pen(Color.FromArgb(62, 82, 112), 1.2f))
            { g.FillPath(tbg, tp); g.DrawPath(tbr, tp); }

            // Xmbi cucak@ ev xmbayin nish@ (OPEN / SOLIDS / STRIPES / 8-BALL!)
            var gBalls = group == BallGroup.None ? new List<Ball>() :
                balls.Where(b => !b.IsCue && !b.IsEight && (group == BallGroup.Solids ? !b.IsStriped : b.IsStriped)).OrderBy(b => b.Number).ToList();
            bool onEightBall = group != BallGroup.None && gBalls.All(b => b.Pocketed);
            string groupLabel = group == BallGroup.None ? "OPEN" : (onEightBall ? "8-BALL!" : (group == BallGroup.Solids ? "SOLIDS" : "STRIPES"));

            Rectangle groupPill = new Rectangle(leftAligned ? trayRect.Right - 84 : trayRect.X + 8, trayRect.Y + 5, 76, 19);
            using (var gp = CreateRoundedRect(groupPill, 8f))
            using (var gbg = new SolidBrush(onEightBall ? Color.FromArgb(72, 240, 196, 62) : Color.FromArgb(26, 38, 58)))
            using (var gbr = new Pen(onEightBall ? Color.Gold : Color.FromArgb(62, 82, 114), 1f))
            using (var gf = new Font("Segoe UI", 6.8f, FontStyle.Bold))
            using (var csf = CenterSf())
            {
                g.FillPath(gbg, gp); g.DrawPath(gbr, gp);
                g.DrawString(groupLabel, gf, onEightBall ? Brushes.Gold : Brushes.LightSteelBlue, groupPill, csf);
            }

            // 7 xaxayin gnderi texer@
            for (int i = 0; i < 7; i++)
            {
                float cx = leftAligned ? trayRect.X + 32 + i * 28 : trayRect.Right - 32 - i * 28;
                RectangleF sr = new RectangleF(cx - 10f, trayRect.Y + trayRect.Height / 2f - 10f, 20f, 20f);
                if (i < gBalls.Count && !gBalls[i].Pocketed) DrawMiniBall(g, gBalls[i], sr, true);
                else
                    using (var es = new SolidBrush(Color.FromArgb(7, 10, 18)))
                    using (var er = new Pen(Color.FromArgb(40, 52, 76), 1.1f))
                    { g.FillEllipse(es, sr); g.DrawEllipse(er, sr); }
            }

            // Avatari shrjanak@, aktiv xaxacoxi taymeri oxak@ ev siluet@
            Rectangle outerRing = new Rectangle(avatarRect.X - 4, avatarRect.Y - 4, avatarRect.Width + 8, avatarRect.Height + 8);
            using (var trackPath = CreateRoundedRect(outerRing, 13f))
            using (var trackPen = new Pen(Color.FromArgb(36, 48, 70), isActive ? 5f : 2f))
                g.DrawPath(trackPen, trackPath);

            if (isActive)
            {
                DrawAvatarTimerRing(g, outerRing, 13f, ballsMoving ? 1f : frac, Color.FromArgb(62, ringColor.R, ringColor.G, ringColor.B), 8.5f);
                DrawAvatarTimerRing(g, outerRing, 13f, ballsMoving ? 1f : frac, ringColor, 4.4f);
            }

            using (var avPath = CreateRoundedRect(avatarRect, 10f))
            using (var avBg = new LinearGradientBrush(avatarRect,
                playerNum == 1 ? Color.FromArgb(36, 108, 194) : Color.FromArgb(182, 48, 60),
                playerNum == 1 ? Color.FromArgb(16, 44, 88) : Color.FromArgb(78, 18, 28),
                LinearGradientMode.ForwardDiagonal))
            using (var avRim = new Pen(isActive ? Color.FromArgb(190, 255, 255, 255) : Color.FromArgb(88, 108, 138), 1.4f))
            {
                g.FillPath(avBg, avPath);
                GraphicsState st = g.Save();
                g.SetClip(avPath);
                using (var halo = new SolidBrush(Color.FromArgb(34, 255, 255, 255)))
                    g.FillEllipse(halo, avatarRect.X + 8, avatarRect.Y + 4, avatarRect.Width - 16, avatarRect.Height - 16);
                using (var sil = new LinearGradientBrush(avatarRect, Color.FromArgb(245, 240, 246, 255), Color.FromArgb(215, 175, 192, 218), LinearGradientMode.Vertical))
                {
                    g.FillEllipse(sil, avatarRect.X + 20, avatarRect.Y + 11, 22, 22);
                    g.FillEllipse(sil, avatarRect.X + 9, avatarRect.Y + 34, 44, 34);
                }
                using (var strip = new SolidBrush(Color.FromArgb(180, 10, 15, 24)))
                    g.FillRectangle(strip, avatarRect.X, avatarRect.Bottom - 16, avatarRect.Width, 16);
                using (var af = new Font("Segoe UI", 8.2f, FontStyle.Bold))
                using (var csf = CenterSf())
                    g.DrawString($"P{playerNum}", af, Brushes.White, new RectangleF(avatarRect.X, avatarRect.Bottom - 16, avatarRect.Width, 16), csf);
                g.Restore(st);
                g.DrawPath(avRim, avPath);
            }

            // Artaqin 5-ankyun astx-beyj@ (mobil 8 Ball Pool oji makardaki nish)
            DrawStarBadge(g, leftAligned ? startX - 6f : startX + barWidth + 6f, 40f, playerNum);
        }

        private void DrawStarBadge(Graphics g, float cx, float cy, int playerNum)
        {
            // 5-ankyun astxi nkarum@ stverov, paylov ev tvov
            using (var shadow = CreateStarPath(cx, cy + 2f, 20f, 9.5f))
            using (var shBr = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
                g.FillPath(shBr, shadow);

            using (var star = CreateStarPath(cx, cy, 20f, 9.5f))
            using (var bg = new LinearGradientBrush(new RectangleF(cx - 20f, cy - 20f, 40f, 40f),
                playerNum == 1 ? Color.FromArgb(72, 178, 255) : Color.FromArgb(248, 86, 98),
                playerNum == 1 ? Color.FromArgb(24, 92, 188) : Color.FromArgb(164, 28, 42),
                LinearGradientMode.Vertical))
            using (var rim = new Pen(Color.FromArgb(245, 232, 168), 1.5f))
            using (var f = new Font("Segoe UI", 9.6f, FontStyle.Bold))
            using (var csf = CenterSf())
            {
                g.FillPath(bg, star);
                g.DrawPath(rim, star);
                g.DrawString(playerNum.ToString(), f, Brushes.Black, new RectangleF(cx - 12f, cy - 10f, 24f, 24f), csf);
                g.DrawString(playerNum.ToString(), f, Brushes.White, new RectangleF(cx - 12f, cy - 11f, 24f, 24f), csf);
            }
        }

        private GraphicsPath CreateStarPath(float cx, float cy, float outerR, float innerR)
        {
            // 5-ankyun astxi erkrachapakan urvagic
            PointF[] pts = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                double ang = -Math.PI / 2.0 + i * Math.PI / 5.0;
                float r = i % 2 == 0 ? outerR : innerR;
                pts[i] = new PointF(cx + (float)Math.Cos(ang) * r, cy + (float)Math.Sin(ang) * r);
            }
            var p = new GraphicsPath();
            p.AddPolygon(pts);
            return p;
        }

        private void DrawAvatarTimerRing(Graphics g, RectangleF r, float rad, float frac, Color color, float thick)
        {
            // Aktiv xaxacoxi avatari shurj jamanaki shrjanaki nkarum@
            if (frac <= 0.002f) return;
            float d = rad * 2f, w = r.Width - d, h = r.Height - d, arc = (float)(Math.PI * rad * 0.5), midX = r.X + r.Width * 0.5f;
            float[] seg = { w * 0.5f, arc, h, arc, w, arc, h, arc, w * 0.5f };
            float rem = seg.Sum() * Math.Min(1f, frac);

            using (var path = new GraphicsPath())
            using (var pen = new Pen(color, thick) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                void AddSeg(int idx, Action<float> draw) { if (rem <= 0f) return; float l = Math.Min(rem, seg[idx]); draw(l); rem -= l; }
                AddSeg(0, l => path.AddLine(midX, r.Y, midX + l, r.Y));
                AddSeg(1, l => path.AddArc(r.Right - d, r.Y, d, d, 270f, 90f * l / seg[1]));
                AddSeg(2, l => path.AddLine(r.Right, r.Y + rad, r.Right, r.Y + rad + l));
                AddSeg(3, l => path.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f * l / seg[3]));
                AddSeg(4, l => path.AddLine(r.Right - rad, r.Bottom, r.Right - rad - l, r.Bottom));
                AddSeg(5, l => path.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f * l / seg[5]));
                AddSeg(6, l => path.AddLine(r.X, r.Bottom - rad, r.X, r.Bottom - rad - l));
                AddSeg(7, l => path.AddArc(r.X, r.Y, d, d, 180f, 90f * l / seg[7]));
                AddSeg(8, l => path.AddLine(r.X + rad, r.Y, r.X + rad + l, r.Y));
                g.DrawPath(pen, path);
            }
        }

        private void DrawMiniBall(Graphics g, Ball b, RectangleF rect, bool showNumber = false)
        {
            // Poqr gndi nkarum@ HUD-um (tverov) ev aj koxmi sharqum
            GraphicsState st = g.Save();
            using (var cp = new GraphicsPath())
            {
                cp.AddEllipse(rect); g.SetClip(cp);
                if (b.IsStriped) { g.FillEllipse(Brushes.White, rect); using (var sb = new SolidBrush(b.Color)) g.FillRectangle(sb, rect.X, rect.Y + rect.Height * 0.25f, rect.Width, rect.Height * 0.5f); }
                else using (var sb = new SolidBrush(b.Color)) g.FillEllipse(sb, rect);

                float ir = rect.Width * (showNumber ? 0.28f : 0.24f);
                g.FillEllipse(Brushes.White, rect.X + rect.Width / 2f - ir, rect.Y + rect.Height / 2f - ir, ir * 2, ir * 2);
                if (showNumber)
                    using (var nf = new Font("Segoe UI", 6.1f, FontStyle.Bold))
                    using (var csf = CenterSf())
                        g.DrawString(b.Number.ToString(), nf, Brushes.Black, rect, csf);

                using (var spec = new SolidBrush(Color.FromArgb(115, 255, 255, 255)))
                    g.FillEllipse(spec, rect.X + rect.Width * 0.22f, rect.Y + rect.Height * 0.12f, rect.Width * 0.34f, rect.Height * 0.20f);
            }
            g.Restore(st);
            using (var outl = new Pen(Color.FromArgb(175, 0, 0, 0), 1f))
                g.DrawEllipse(outl, rect);
        }

        private void DrawBallReturnTrack(Graphics g)
        {
            // Aj koxmum xpac gnderi veradardzi sharq@
            using (var tp = CreateRoundedRect(ballTrackRect, 14))
            using (var tb = new SolidBrush(Color.FromArgb(18, 25, 38)))
            using (var or = new Pen(Color.FromArgb(75, 92, 118), 2.5f)) { g.FillPath(tb, tp); g.DrawPath(or, tp); }

            using (var ip = CreateRoundedRect(new RectangleF(ballTrackRect.X + 6, ballTrackRect.Y + 6, ballTrackRect.Width - 12, ballTrackRect.Height - 12), 10))
            using (var ir = new Pen(Color.FromArgb(45, 58, 78), 1.5f)) g.DrawPath(ir, ip);

            using (var c = new Pen(Color.FromArgb(75, 92, 118), 3f))
            { g.DrawLine(c, tableOuter.Right - 4, ballTrackRect.Y + 18, ballTrackRect.X + 4, ballTrackRect.Y + 18); g.DrawLine(c, tableOuter.Right - 4, ballTrackRect.Y + 32, ballTrackRect.X + 4, ballTrackRect.Y + 32); }

            var pocketed = balls.Where(b => b.Pocketed && !b.IsCue).OrderBy(b => b.PocketOrder).ToList();
            float r = 12f, cx = ballTrackRect.X + ballTrackRect.Width / 2f;
            for (int i = 0; i < pocketed.Count; i++)
            {
                float cy = ballTrackRect.Bottom - 18 - i * (r * 2.05f);
                if (cy - r < ballTrackRect.Top + 10) break;
                DrawMiniBall(g, pocketed[i], new RectangleF(cx - r, cy - r, r * 2, r * 2));
            }
        }

        private void DrawTable(Graphics g)
        {
            // Sexani stver@, payte shrjanak@, bortikner@, ktor@ ev luzer@
            using (var sp = CreateRoundedRect(new RectangleF(tableOuter.X + 6, tableOuter.Y + 12, tableOuter.Width, tableOuter.Height), 30))
            using (var sb = new SolidBrush(Color.FromArgb(145, 0, 0, 0))) g.FillPath(sb, sp);

            using (var op = CreateRoundedRect(tableOuter, 28))
            using (var wb = new LinearGradientBrush(tableOuter, Color.FromArgb(138, 52, 34), Color.FromArgb(78, 22, 14), LinearGradientMode.Vertical))
            using (var or = new Pen(Color.FromArgb(46, 14, 10), 2.5f)) { g.FillPath(wb, op); g.DrawPath(or, op); }

            // Sexani 4 ankyunneri ev kentroni metalayin amracumner@
            float sz = 48f;
            using (var mb = new LinearGradientBrush(new RectangleF(0, 0, sz, sz), Color.FromArgb(98, 104, 118), Color.FromArgb(44, 48, 56), LinearGradientMode.ForwardDiagonal))
            using (var mr = new Pen(Color.FromArgb(24, 26, 32), 1.5f))
            {
                foreach (var c in new[] { new PointF(tableOuter.Left, tableOuter.Top), new PointF(tableOuter.Right - sz, tableOuter.Top), new PointF(tableOuter.Left, tableOuter.Bottom - sz), new PointF(tableOuter.Right - sz, tableOuter.Bottom - sz) })
                    using (var p = CreateRoundedRect(new RectangleF(c.X, c.Y, sz, sz), 20)) { g.FillPath(mb, p); g.DrawPath(mr, p); }

                float midX = tableFelt.Left + tableFelt.Width / 2f;
                using (var pt = CreateRoundedRect(new RectangleF(midX - 30, tableOuter.Top, 60, 26), 10)) { g.FillPath(mb, pt); g.DrawPath(mr, pt); }
                using (var pb = CreateRoundedRect(new RectangleF(midX - 30, tableOuter.Bottom - 26, 60, 26), 10)) { g.FillPath(mb, pb); g.DrawPath(mr, pb); }
            }

            // Bortikneri vra spitak keter@
            using (var mk = new SolidBrush(Color.FromArgb(225, 215, 195)))
            {
                for (int i = 1; i <= 7; i++) if (i != 4) { float x = tableFelt.Left + tableFelt.Width / 8f * i; g.FillEllipse(mk, x - 2.5f, tableOuter.Top + 12f, 5f, 5f); g.FillEllipse(mk, x - 2.5f, tableOuter.Bottom - 17f, 5f, 5f); }
                for (int i = 1; i <= 3; i++) { float y = tableFelt.Top + tableFelt.Height / 4f * i; g.FillEllipse(mk, tableOuter.Left + 12f, y - 2.5f, 5f, 5f); g.FillEllipse(mk, tableOuter.Right - 17f, y - 2.5f, 5f, 5f); }
            }

            // Nerqin kapuyt bortikner@ ev ktor@
            using (var cb = new SolidBrush(Color.FromArgb(16, 68, 122))) g.FillRectangle(cb, tableFelt.X - 11, tableFelt.Y - 11, tableFelt.Width + 22, tableFelt.Height + 22);
            using (var fp = new GraphicsPath()) { fp.AddRectangle(tableFelt); using (var pgb = new PathGradientBrush(fp) { CenterColor = Color.FromArgb(46, 152, 212), SurroundColors = new[] { Color.FromArgb(24, 98, 152) } }) g.FillRectangle(pgb, tableFelt); }
            using (var ish = new Pen(Color.FromArgb(115, 8, 34, 62), 6f)) g.DrawRectangle(ish, tableFelt.X + 2, tableFelt.Y + 2, tableFelt.Width - 4, tableFelt.Height - 4);
            using (var lp = new Pen(Color.FromArgb(65, 255, 255, 255), 1.4f)) g.DrawLine(lp, tableFelt.Left + tableFelt.Width * 0.25f, tableFelt.Top, tableFelt.Left + tableFelt.Width * 0.25f, tableFelt.Bottom);
            using (var spb = new SolidBrush(Color.FromArgb(95, 255, 255, 255))) g.FillEllipse(spb, tableFelt.Left + tableFelt.Width * 0.72f - 3f, tableFelt.Top + tableFelt.Height * 0.5f - 3f, 6f, 6f);

            // Luzeri nkarum@՝ xore sev ancyalov ev nerqin stverov
            using (var outerRim = new SolidBrush(Color.FromArgb(30, 32, 38)))
            using (var holeBrush = new SolidBrush(Color.FromArgb(6, 8, 12)))
            using (var rimPen = new Pen(Color.FromArgb(64, 70, 82), 1.8f))
                foreach (var p in pockets)
                {
                    float r = pocketDrawRadius;
                    g.FillEllipse(outerRim, p.X - r - 3, p.Y - r - 3, (r + 3) * 2, (r + 3) * 2);
                    g.FillEllipse(holeBrush, p.X - r, p.Y - r, r * 2, r * 2);
                    g.DrawEllipse(rimPen, p.X - r, p.Y - r, r * 2, r * 2);
                }
        }

        private void DrawBalls(Graphics g)
        {
            // Sexani vra bolor chxpac gnderi nkarum@ stverov ev paylov
            using (var nf = new Font("Segoe UI", 7.6f, FontStyle.Bold))
            using (var sh = new SolidBrush(Color.FromArgb(95, 0, 14, 30)))
            using (var spec = new SolidBrush(Color.FromArgb(145, 255, 255, 255)))
            using (var outl = new Pen(Color.FromArgb(120, 0, 0, 0), 1f))
            using (var bw = new SolidBrush(Color.FromArgb(246, 246, 244)))
            using (var cw = new SolidBrush(Color.FromArgb(248, 248, 245)))
            using (var sf = CenterSf())
            {
                foreach (var b in balls)
                {
                    if (b.Pocketed) continue;
                    float d = b.Radius * 2;
                    RectangleF rect = new RectangleF(b.X - b.Radius, b.Y - b.Radius, d, d);
                    g.FillEllipse(sh, rect.X + 2.8f, rect.Y + 3.2f, d, d);

                    GraphicsState st = g.Save();
                    using (var cp = new GraphicsPath())
                    {
                        cp.AddEllipse(rect); g.SetClip(cp);
                        using (var bb = new SolidBrush(b.Color))
                        {
                            if (b.IsStriped) { g.FillEllipse(bw, rect); g.FillRectangle(bb, b.X - b.Radius, b.Y - b.Radius * 0.52f, d, b.Radius * 1.04f); }
                            else g.FillEllipse(bb, rect);
                        }
                        if (!b.IsCue) { float ir = b.Radius * 0.47f; g.FillEllipse(cw, b.X - ir, b.Y - ir, ir * 2, ir * 2); g.DrawString(b.Number.ToString(), nf, Brushes.Black, rect, sf); }
                        using (var sb = new PathGradientBrush(cp) { CenterPoint = new PointF(b.X - b.Radius * 0.35f, b.Y - b.Radius * 0.35f), CenterColor = Color.FromArgb(30, 255, 255, 255), SurroundColors = new[] { Color.FromArgb(80, 0, 0, 0) } })
                            g.FillEllipse(sb, rect);
                        g.FillEllipse(spec, b.X - b.Radius * 0.54f, b.Y - b.Radius * 0.64f, b.Radius * 0.46f, b.Radius * 0.28f);
                    }
                    g.Restore(st);
                    g.DrawEllipse(outl, rect);
                }
            }
        }

        private void DrawAimingSystem(Graphics g)
        {
            // Nshan brnelu gcer@, kiy@ ev harvaci ujin cucich@
            float nx = (float)Math.Cos(aimAngle), ny = (float)Math.Sin(aimAngle);
            Ball cue = balls.First(b => b.IsCue);
            float hitDist = FindFirstHitDistance(cue, nx, ny, out Ball tb);
            PointF gc = new PointF(cue.X + nx * hitDist, cue.Y + ny * hitDist);

            // Stverov spitak gic nkarox lokal funkcia
            void DrawDoubleLine(PointF p1, PointF p2, float sw, int sa, float lw, int la)
            {
                using (var s = new Pen(Color.FromArgb(sa, 0, 0, 0), sw)) using (var l = new Pen(Color.FromArgb(la, 255, 255, 255), lw))
                { g.DrawLine(s, p1, p2); g.DrawLine(l, p1, p2); }
            }

            // Himnakan uxxutyun@ ev urvagic@ (ghost ball)
            DrawDoubleLine(new PointF(cue.X, cue.Y), gc, 4.5f, 110, 2.5f, 245);
            using (var gs = new Pen(Color.FromArgb(110, 0, 0, 0), 4f))
            using (var gp = new Pen(Color.FromArgb(245, 255, 255, 255), 2.2f))
            { g.DrawEllipse(gs, gc.X - cue.Radius, gc.Y - cue.Radius, cue.Radius * 2, cue.Radius * 2); g.DrawEllipse(gp, gc.X - cue.Radius, gc.Y - cue.Radius, cue.Radius * 2, cue.Radius * 2); }

            // Baxumic heto myus gndi ev bitoki uxxutyunner@
            if (tb != null)
            {
                float tdx = tb.X - gc.X, tdy = tb.Y - gc.Y, tlen = (float)Math.Sqrt(tdx * tdx + tdy * tdy);
                if (tlen > 0.01f)
                {
                    float tnx = tdx / tlen, tny = tdy / tlen;
                    DrawDoubleLine(new PointF(tb.X, tb.Y), new PointF(tb.X + tnx * 130f, tb.Y + tny * 130f), 4.5f, 110, 2.5f, 245);
                    float dot = nx * tnx + ny * tny, dx = nx - dot * tnx, dy = ny - dot * tny, dl = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (dl > 0.05f)
                        DrawDoubleLine(gc, new PointF(gc.X + dx / dl * Math.Min(85f, 35f + dl * 65f), gc.Y + dy / dl * Math.Min(85f, 35f + dl * 65f)), 4f, 100, 2f, 225);
                }
            }

            // Kiyi nkarum@՝ stverov ev detalanerov
            float pullOff = 20f + pullPower * 120f, stickLen = 285f;
            PointF tip = new PointF(cue.X - nx * pullOff, cue.Y - ny * pullOff),
                   mid = new PointF(cue.X - nx * (pullOff + stickLen * 0.56f), cue.Y - ny * (pullOff + stickLen * 0.56f)),
                   butt = new PointF(cue.X - nx * (pullOff + stickLen), cue.Y - ny * (pullOff + stickLen));

            using (var ss = new Pen(Color.FromArgb(95, 0, 0, 0), 7.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(ss, tip.X + 3, tip.Y + 4, butt.X + 3, butt.Y + 4);
            using (var sp = new Pen(Color.FromArgb(234, 212, 174), 5f) { StartCap = LineCap.Round }) g.DrawLine(sp, tip, mid);
            using (var bp = new Pen(Color.FromArgb(196, 174, 138), 6.5f) { EndCap = LineCap.Round }) g.DrawLine(bp, mid, butt);
            using (var di = new Pen(Color.FromArgb(26, 28, 34), 6.5f)) g.DrawLine(di, mid, new PointF(mid.X - nx * 16f, mid.Y - ny * 16f));
            using (var gr = new Pen(Color.FromArgb(232, 192, 82), 6.5f)) g.DrawLine(gr, mid, new PointF(mid.X - nx * 4f, mid.Y - ny * 4f));
            using (var tp = new Pen(Color.FromArgb(65, 165, 225), 5f)) g.DrawLine(tp, tip, new PointF(tip.X - nx * 8f, tip.Y - ny * 8f));

            // Harvaci ujin cucich@ (erb kiy@ het e qashvum)
            if (!isPullingCue) return;
            float bw = 92f, bh = 9f, bx = cue.X - bw / 2f, by = cue.Y + cue.Radius + 16f;
            if (by + bh > tableFelt.Bottom) by = cue.Y - cue.Radius - 25f;
            RectangleF bgRect = new RectangleF(bx, by, bw, bh);
            using (var p = CreateRoundedRect(bgRect, 4))
            using (var b = new SolidBrush(Color.FromArgb(215, 14, 20, 32)))
            using (var br = new Pen(Color.FromArgb(180, 255, 255, 255), 1.2f))
            {
                g.FillPath(b, p);
                if (pullPower > 0.01f)
                    using (var fp = CreateRoundedRect(new RectangleF(bx + 1f, by + 1f, Math.Max(4f, (bw - 2f) * pullPower), bh - 2f), 3))
                    using (var fb = new SolidBrush(Color.FromArgb((int)(75 + 175 * pullPower), (int)(215 - 145 * pullPower), 55))) g.FillPath(fb, fp);
                g.DrawPath(br, p);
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
                float ocx = b.X - cue.X, ocy = b.Y - cue.Y, proj = ocx * nx + ocy * ny;
                if (proj <= 0) continue;
                float perpSq = ocx * ocx + ocy * ocy - proj * proj, sumR = cue.Radius + b.Radius;
                if (perpSq < sumR * sumR)
                {
                    float t = proj - (float)Math.Sqrt(sumR * sumR - perpSq);
                    if (t >= 0 && t < maxDist) { maxDist = t; hitBall = b; }
                }
            }
            return Math.Max(0, maxDist);
        }

        private void DrawGameOverBanner(Graphics g)
        {
            // Xaxi avarti haxtox@ cuyc tvox patuhan@
            Rectangle br = new Rectangle(310, 300, 500, 120);
            using (var p = CreateRoundedRect(br, 16))
            using (var bg = new SolidBrush(Color.FromArgb(244, 18, 28, 46)))
            using (var bd = new Pen(Color.FromArgb(245, 198, 64), 2.5f))
            using (var wf = new Font("Segoe UI", 18, FontStyle.Bold))
            using (var sf = new Font("Segoe UI", 10f))
            using (var csf = CenterSf())
            {
                g.FillPath(bg, p); g.DrawPath(bd, p);
                g.DrawString(bannerTitle, wf, Brushes.Gold, new RectangleF(br.X, br.Y + 14, br.Width, 40), csf);
                g.DrawString(bannerSubtitle, sf, Brushes.WhiteSmoke, new RectangleF(br.X, br.Y + 54, br.Width, 24), csf);
                g.DrawString("Нажмите NEW MATCH или кнопку меню", sf, Brushes.LightSteelBlue, new RectangleF(br.X, br.Y + 80, br.Width, 24), csf);
            }
        }

        private GraphicsPath CreateRoundedRect(RectangleF b, float r)
        {
            // Kloracvac ankyunnerov uxxankyun sarqox funkcia
            float d = r * 2;
            var p = new GraphicsPath();
            p.AddArc(b.X, b.Y, d, d, 180, 90);
            p.AddArc(b.Right - d, b.Y, d, d, 270, 90);
            p.AddArc(b.Right - d, b.Bottom - d, d, d, 0, 90);
            p.AddArc(b.X, b.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}