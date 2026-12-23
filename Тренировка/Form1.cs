using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Тренировка
{
    public partial class Form1 : Form
    {
        private Random rnd = new Random();
        private Timer GT =new Timer();
        private List<Rectangle> obstacles = new List<Rectangle>();
        private List<Rectangle> bullets = new List<Rectangle>();
        private Rectangle player;
        private HashSet<Keys> pressedKeys = new HashSet<Keys>();

        private const int sizePlayer =10;
        private const int sizeObstacle = 20;
        private int speedPlayer=5;
        private int speedObstacle = 3;
        private double timecurrent = 0.0;
        private bool gameRunning = false;
        private bool wasShooting = false;
        private int speedBullet = 10;
        private int sizeBullet = 1;
        public Form1()
        {
            InitializeComponent();
            GT.Interval = 30;
           
            // Рисование поля
            pictureBoxField.BackColor = Color.Aqua;
         
            //Клава
            this.KeyPreview = true;
            this.KeyDown += Form1_KeyDown;
            this.KeyUp += Form1_KeyUp;
            // Фокус на форму, чтобы клавиши работали сразу
            this.Focus();
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.W || e.KeyCode == Keys.A ||
                e.KeyCode == Keys.S || e.KeyCode == Keys.D||
                e.KeyCode==Keys.K)
            {
                pressedKeys.Add(e.KeyCode);
            }
        }

        private void Form1_KeyUp(object sender, KeyEventArgs e)
        {
            pressedKeys.Remove(e.KeyCode);
        }

        private void PictureBoxField_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;

            // Препятствия — серые квадраты
            using (var brush = new SolidBrush(Color.Gray))
            {
                foreach (var r in obstacles)
                    g.FillRectangle(brush, r);
            }
            using (var brush = new SolidBrush(Color.DarkRed))
            {
                foreach (var r in bullets)
                    g.FillRectangle(brush, r);
            }
            // Игрок — красный квадрат
            if (gameRunning || player.Width > 0)
            {
                using (var brush = new SolidBrush(Color.Red))
                    g.FillRectangle(brush, player);
            }
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            obstacles.Clear();
            pressedKeys.Clear();
            resettimer();

            player = new Rectangle(
                pictureBoxField.Width/2-sizePlayer/2,
                pictureBoxField.Height - sizePlayer - 10,
                sizePlayer,sizePlayer);
            gameRunning = true;
            GT.Start();
            pictureBoxField.Invalidate();
            this.Focus();
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            gameRunning = false;
            GT.Stop();
            pictureBoxField.Invalidate();
            
        }

        private void gameTimer_Tick(object sender, EventArgs e)
        {
            if (!gameRunning) return;

            timecurrent = Math.Round(timecurrent + 0.03, 2);
            lblTime.Text = timecurrent.ToString();

            MovePlayer();

            // 1. Двигаем препятствия и удаляем улетевшие за нижний край
            for (int i = 0; i < obstacles.Count; i++)
            {
                var r = obstacles[i];
                r.Y += speedObstacle;
                obstacles[i] = r;
            }
            obstacles.RemoveAll(r => r.Y > pictureBoxField.Height);

            // 2. Спавним новые препятствия
            if (rnd.Next(100) < 30)
            {
                int x = rnd.Next(0, pictureBoxField.Width - sizeObstacle);
                obstacles.Add(new Rectangle(x, -sizeObstacle, sizeObstacle, sizeObstacle));
            }

            // 3. Создаём новую пулю, если нажат пробел
            if (wasShooting)
            {
                // Спавним пулю по центру верхнего края игрока
                int bulletX = player.X + sizePlayer / 2 - sizeBullet / 2;
                bullets.Add(new Rectangle(bulletX, player.Y, sizeBullet, sizeBullet));
                wasShooting = false;
            }

            // 4. Двигаем ВСЕ существующие пули вверх (независимо от нажатия пробела)
            for (int i = 0; i < bullets.Count; i++)
            {
                var b = bullets[i];
                b.Y -= speedBullet;
                bullets[i] = b;
            }
            bullets.RemoveAll(b => b.Y < -sizeBullet);

            // 5. Проверяем столкновения (обратные циклы с конца списка)
            for (int i = obstacles.Count - 1; i >= 0; i--)
            {
                // Сначала проверяем столкновение препятствия с игроком
                if (obstacles[i].IntersectsWith(player))
                {
                    gameRunning = false;
                    GT.Stop();
                    MessageBox.Show("Игра окончена! Вы врезались в препятствие.",
                                    "Game Over", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return; // Выходим из метода сразу после проигрыша
                }

                // Затем проверяем попадание пуль в это препятствие
                for (int j = bullets.Count - 1; j >= 0; j--)
                {
                    if (obstacles[i].IntersectsWith(bullets[j]))
                    {
                        obstacles.RemoveAt(i); // Удаляем препятствие
                        bullets.RemoveAt(j);   // Удаляем пулю, чтобы не летела насквозь
                        break; // Препятствие уже уничтожено, переходим к следующему
                    }
                }
            }

            // 6. Перерисовать поле
            pictureBoxField.Invalidate();
        }

        private void MovePlayer()
        {
            int dx = 0, dy = 0;

            if (pressedKeys.Contains(Keys.W)) dy -= speedPlayer;
            if (pressedKeys.Contains(Keys.S)) dy += speedPlayer;
            if (pressedKeys.Contains(Keys.A)) dx -= speedPlayer;
            if (pressedKeys.Contains(Keys.D)) dx += speedPlayer;
            if (pressedKeys.Contains(Keys.K)) wasShooting=true;
            int newX = player.X + dx;
            int newY = player.Y + dy;

            // Ограничиваем в пределах поля
            newX = Math.Max(0, Math.Min(pictureBoxField.Width - sizePlayer, newX));
            newY = Math.Max(0, Math.Min(pictureBoxField.Height - sizePlayer, newY));

            player = new Rectangle(newX, newY, sizePlayer, sizePlayer);
        }

        private void label2_Click(object sender, EventArgs e)
        {

        }
        private void resettimer()
        {
            timecurrent = 0.0;
            lblTime.Text = timecurrent.ToString();
        }
    }
}
