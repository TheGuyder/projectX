using System;
using System.Drawing;
using System.Windows.Forms;

namespace Parking
{
    public class Form1 : Form
    {
        const int size = 56;
        Game game = new Game();
        Timer timer = new Timer();

        // Картинки читаем один раз при запуске.
        string folder = Application.StartupPath + @"\Images\";
        Image road, sidewalk, corner, asphalt, stripes, place, car, other;
        Font title = new Font("Segoe UI", 15, FontStyle.Bold);
        Font text = new Font("Segoe UI", 11);

        int oldX, oldY, oldDirection, turn, frame;

        private void InitializeComponent()
        {
            this.SuspendLayout();
            // 
            // Form1
            // 
            this.ClientSize = new System.Drawing.Size(709, 486);
            this.Name = "Form1";
            this.ResumeLayout(false);

        }

        bool blocked, finished, restarted;
        const int frames = 5;
        Bitmap background;
        int drawnLevel = -1;

        public Form1()
        {
            Text = "Автопарковка";
            ClientSize = new Size(12 * size + 32, 9 * size + 118);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(21, 33, 45);
            DoubleBuffered = true; // Убираем мерцание картинки.

            road = Image.FromFile(folder + "road.png");
            sidewalk = Image.FromFile(folder + "sidewalk.png");
            asphalt = Image.FromFile(folder + "asphalt.png");
            corner = Image.FromFile(folder + "corner.png");
            stripes = Image.FromFile(folder + "roadWithStripes.png");
            place = Image.FromFile(folder + "parkingplace.png");
            car = Image.FromFile(folder + "car.png");
            other = Image.FromFile(folder + "obstacle.png");

            game.Start(0);
            KeyDown += PressKey;
            timer.Interval = 15;
            timer.Tick += Animate;
        }

        void PressKey(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                timer.Stop();
                game.Start(game.level);
                blocked = false;
                restarted = false;
                finished = false;
                Invalidate();
                return;
            }

            if (timer.Enabled) return;

            if (finished)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    game.Start((game.level + 1) % game.maps.Length);
                    finished = false;
                    Invalidate();
                }
                return;
            }

            if (e.KeyCode == Keys.W) turn = 0;
            else if (e.KeyCode == Keys.R) turn = -1;
            else if (e.KeyCode == Keys.T) turn = 1;
            else return;

            // Запоминаем положение до хода для плавного движения.
            oldX = game.x;
            oldY = game.y;
            oldDirection = game.direction;
            restarted = false;
            blocked = !game.Move(turn);
            if (!blocked)
            {
                frame = 0;
                timer.Start();
            }
            Invalidate();
        }

        void Animate(object sender, EventArgs e)
        {
            frame++;
            if (frame == frames)
            {
                timer.Stop();
                // Сначала показываем въезд на полосу, потом возвращаем машину.
                restarted = game.OnAsphalt();
                if (restarted) game.Start(game.level);
                finished = game.Parked();
            }
            Invalidate(); // Просим форму нарисовать новый кадр.
        }

        // Рисуем картинку вокруг заданного центра.
        void DrawSprite(Graphics g, Image image, float x, float y, float angle, bool isCar)
        {
            var state = g.Save();
            g.TranslateTransform(x, y);
            g.RotateTransform(angle);
            if (isCar)
            {
                // Один масштаб по обеим осям. Центр машины на полклетки выше задней оси.
                float scale = Math.Min((size - 3f) / image.Width, (size * 2f - 4) / image.Height);
                float w = image.Width * scale;
                float h = image.Height * scale;
                float top = -size / 2f - h / 2;
                g.FillRectangle(Brushes.DarkSlateGray, -w / 2 + 1, top + 2, w, h);
                g.DrawImage(image, -w / 2, top, w, h);
                if (image == car)
                {
                    // Белая стрелка помогает найти свою машину.
                    g.FillPolygon(Brushes.White, new Point[] {
                        new Point(0,-40), new Point(11,-19),
                        new Point(0,-24), new Point(-11,-19) });
                }
            }
            else
            {
                g.DrawImage(image, -size / 2, -size / 2, size, size);
                if (image == asphalt)
                {
                    // Верх картинки смотрит от тротуара к дороге.
                    using (Pen pen = new Pen(Brushes.White, 4))
                    {
                        for (int i = -10; i <= 3; i += 13)
                            g.DrawLines(pen, new Point[] {new Point(-11,i+7),
                                new Point(0,i), new Point(11,i+7)});
                    }
                }
                if (image == sidewalk)
                {
                    // Тротуар темнее опасной полосы.
                    using (Brush shade = new SolidBrush(Color.FromArgb(155, 16, 29, 48)))
                        g.FillRectangle(shade, -28, -28, 56, 56);
                }
            }
            g.Restore(state);
        }

        void DrawMap(Graphics g)
        {
            string[] map = game.maps[game.level];
            for (int row = 0; row < 9; row++)
            {
                for (int col = 0; col < 12; col++)
                {
                    char cell = map[row][col];
                    int x = col * size;
                    int y = row * size;
                    Image tile = road;
                    if (cell == '#') tile = sidewalk;
                    if (cell == '|' || cell == '-') tile = stripes;
                    if (cell == 'P' || cell == '=') tile = place;
                    int angle = (cell == '-' || cell == '=') ? 90 : 0;
                    if (cell >= '0' && cell <= '3')
                    {
                        tile = corner;
                        angle = (cell - '0') * 90;
                    }
                    if (cell == '!')
                    {
                        tile = asphalt;
                        angle = game.AsphaltAngle(col, row);
                    }
                    DrawSprite(g, tile, x + size / 2, y + size / 2, angle, false);
                }
            }

            // Сначала рисуем всю дорогу, затем машины поверх неё.
            for (int row = 0; row < 9; row++)
            {
                for (int col = 0; col < 12; col++)
                {
                    int x = col * size + size / 2;
                    int y = row * size + size / 2;
                    if (map[row][col] == 'V')
                        DrawSprite(g, other, x, y + size, 0, true);
                    if (map[row][col] == 'H')
                        DrawSprite(g, other, x + size, y, -90, true);
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            string label = "ПАРКОВКА   /   0" + (game.level + 1);
            for (int i = 0; i < game.maps.Length; i++)
                g.FillRectangle(i <= game.level ? Brushes.Aquamarine : Brushes.SlateGray,
                    287 + 28 * i, 25, 22, 4);
            g.DrawString(label, title, Brushes.White, 14, 13);
            g.DrawString("Ходов  " + game.moves, text, Brushes.LightCyan, 584, 18);

            g.TranslateTransform(16, 54);
            // Фон неподвижный, поэтому рисуем его один раз при смене карты.
            if (drawnLevel != game.level)
            {
                if (background != null) background.Dispose();
                background = new Bitmap(12 * size, 9 * size);
                using (Graphics canvas = Graphics.FromImage(background))
                {
                    canvas.Clear(Color.FromArgb(99, 130, 120));
                    DrawMap(canvas);
                }
                drawnLevel = game.level;
            }
            g.DrawImageUnscaled(background, 0, 0);

            float x = game.x;
            float y = game.y;
            float angle = game.direction * 90;
            if (timer.Enabled)
            {
                // Один ход состоит из пяти маленьких шагов.
                float part = (float)frame / frames;
                x = oldX + (game.x - oldX) * part;
                y = oldY + (game.y - oldY) * part;
                angle = oldDirection * 90 + turn * 90 * part;
            }
            DrawSprite(g, car, x * size + size / 2, y * size + size / 2, angle, true);
            g.ResetTransform();

            string hint = "Займи место между белыми линиями. Синяя полоса — сброс уровня.";
            if (restarted) hint = "Заезд на синий асфальт. Уровень начат заново.";
            if (blocked) hint = "Путь занят. Попробуй другой манёвр.";
            if (finished)
            {
                hint = "Припарковано!   Enter — следующий уровень";
                if (game.level == game.maps.Length - 1)
                    hint = "Все уровни пройдены!   Enter — сыграть снова";
            }
            g.DrawString(hint, text, Brushes.Aquamarine, 14, 565);
            g.DrawString("W   Вперёд       R   Налево       T   Направо       Пробел   Заново",
                         text, Brushes.White, 14, 591);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Dispose();
            if (background != null) background.Dispose();
            foreach (Image image in new Image[] { road, sidewalk, corner, asphalt, stripes, place, car, other })
                image.Dispose();
            title.Dispose();
            text.Dispose();
            base.OnFormClosed(e);
        }
    }
}
