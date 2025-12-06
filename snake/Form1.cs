using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;

namespace snake
{
    public partial class Form1 : Form
    {
        // Lista para representar la serpiente (cada segmento es un PictureBox)
        private List<PictureBox> snake = new List<PictureBox>();
        // Dirección actual de la serpiente
        private string direction = "Right";
        // Comida actual (ahora es un PictureBox)
        private PictureBox food;
        // Generador de posiciones aleatorias
        private Random rand = new Random();
        // Puntaje y tiempo
        private int score = 0;
        private int time = 0;
        // Tamaño de cada segmento
        private int segmentSize = 20;

        // Sistema de jugadores y resultados
        private string playerName = "";
        private const string resultsFile = "snake_results.csv";
        private List<GameResult> results = new List<GameResult>();
        private string lastSavedDate = ""; // para resaltar el resultado recién guardado

        // DataGridView para mostrar los mejores resultados
        private DataGridView dgvResults;

        // Label para el título de la tabla de resultados (se agregó para evitar errores de contexto)
        private Label lblTablaResultados;

        public Form1()
        {
            InitializeComponent();
            this.KeyPreview = true;
            this.KeyDown += Form1_KeyDown;
            gameTimer.Tick += GameTimer_Tick;
            timeTimer.Tick += TimeTimer_Tick;
            btnStart.Visible = true;

            // Inicializar y configurar el DataGridView
            dgvResults = new DataGridView
            {
                Location = new Point(650, 50),
                Size = new Size(400, 400),
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                RowHeadersVisible = false,
                Visible = false,
                Font = new Font("Segoe UI", 10)
            };
            dgvResults.Columns.Add("Jugador", "Jugador");
            dgvResults.Columns.Add("Puntaje", "Puntaje");
            dgvResults.Columns.Add("Tiempo", "Tiempo (s)");
            dgvResults.Columns.Add("Fecha", "Fecha");
            this.Controls.Add(dgvResults);

            // Inicializar lblTablaResultados (se usará para mostrar el título encima de la tabla)
            lblTablaResultados = new Label
            {
                Text = "Mejores resultados",
                AutoSize = false,
                Size = new Size(dgvResults.Width, 30),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                Visible = false
            };
            this.Controls.Add(lblTablaResultados);

            // Cargar historial al iniciar
            LoadResults();
            ShowResultsTable();
        }

        /// <summary>
        /// Solicita el nombre del jugador antes de iniciar el juego.
        /// </summary>
        private bool AskPlayerName()
        {
            while (true)
            {
                string input = InputBox("Ingresa tu nombre:", "Snake - Jugador");
                if (string.IsNullOrWhiteSpace(input))
                {
                    MessageBox.Show("Por favor, escribe tu nombre para jugar.", "Nombre requerido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                else
                {
                    playerName = input.Trim();
                    return true;
                }
            }
        }

        /// <summary>
        /// Evento para iniciar el juego desde el botón.
        /// </summary>
        private void btnStart_Click(object sender, EventArgs e)
        {
            if (AskPlayerName())
            {
                btnStart.Visible = false;
                dgvResults.Visible = false;
                lblTablaResultados.Visible = false;
                StartGame();
            }
        }

        /// <summary>
        /// Inicia o reinicia el juego.
        /// </summary>
        private void StartGame()
        {
            // Limpiar área de juego
            gameArea.Controls.Clear();
            snake.Clear();
            direction = "Right";
            score = 0;
            time = 0;
            lblScore.Text = "Puntaje: 0";
            lblTime.Text = "Tiempo: 0";
            lastSavedDate = "";

            // Crear serpiente inicial (3 segmentos)
            int startX = gameArea.Width / 2;
            int startY = gameArea.Height / 2;
            for (int i = 0; i < 3; i++)
            {
                PictureBox segment = new PictureBox
                {
                    BackColor = Color.LimeGreen,
                    Size = new Size(segmentSize, segmentSize),
                    Location = new Point(startX - i * segmentSize, startY)
                };
                snake.Add(segment);
                gameArea.Controls.Add(segment);
            }

            // Crear comida
            CreateFood();

            // Iniciar timers
            gameTimer.Start();
            timeTimer.Start();
        }

        /// <summary>
        /// Crea la comida como PictureBox con imagen.
        /// </summary>
        private void CreateFood()
        {
            if (food != null)
            {
                if (gameArea.Controls.Contains(food))
                    gameArea.Controls.Remove(food);
                food.Dispose();
                food = null;
            }

            int foodSize = 40;
            food = new PictureBox
            {
                Size = new Size(foodSize, foodSize),
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = Color.Transparent
            };
            try
            {
                food.Image = Properties.Resources.Manzana;
            }
            catch
            {
                // Si no existe la imagen en recursos, usar un color de relleno
                food.BackColor = Color.Red;
            }

            Point pos = Point.Empty;
            // Cálculo seguro de celdas disponibles (evita ArgumentOutOfRange en Random)
            int maxXCells = (gameArea.Width - foodSize) / segmentSize;
            int maxYCells = (gameArea.Height - foodSize) / segmentSize;
            maxXCells = Math.Max(0, maxXCells);
            maxYCells = Math.Max(0, maxYCells);

            // Intentar ubicar comida en una posición libre; limitamos intentos para evitar bucle infinito
            const int maxAttempts = 100;
            int attempts = 0;
            do
            {
                int cellX = (maxXCells > 0) ? rand.Next(0, maxXCells + 1) : 0;
                int cellY = (maxYCells > 0) ? rand.Next(0, maxYCells + 1) : 0;
                pos = new Point(cellX * segmentSize, cellY * segmentSize);

                Rectangle foodRect = new Rectangle(pos, new Size(foodSize, foodSize));
                bool collides = snake.Any(s => s.Bounds.IntersectsWith(foodRect));
                if (!collides)
                    break;

                attempts++;
            } while (attempts < maxAttempts);

            // Si no se halló posición libre, colocar en 0,0 como fallback
            food.Location = pos;
            gameArea.Controls.Add(food);
            food.BringToFront();
        }

        /// <summary>
        /// Verifica si la serpiente contiene una posición específica.
        /// (No se usa ahora para comida más grande; se mantiene para compatibilidad.)
        /// </summary>
        private bool SnakeContains(Point pos)
        {
            foreach (var segment in snake)
            {
                if (segment.Location == pos)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Evento de timer para mover la serpiente.
        /// </summary>
        private void GameTimer_Tick(object sender, EventArgs e)
        {
            MoveSnake();
            CheckCollision();
        }

        /// <summary>
        /// Mueve la serpiente en la dirección actual.
        /// </summary>
        private void MoveSnake()
        {
            if (snake.Count == 0) return;

            Point newHeadPos = snake[0].Location;
            switch (direction)
            {
                case "Up":
                    newHeadPos.Y -= segmentSize;
                    break;
                case "Down":
                    newHeadPos.Y += segmentSize;
                    break;
                case "Left":
                    newHeadPos.X -= segmentSize;
                    break;
                case "Right":
                    newHeadPos.X += segmentSize;
                    break;
            }

            for (int i = snake.Count - 1; i > 0; i--)
            {
                snake[i].Location = snake[i - 1].Location;
            }
            snake[0].Location = newHeadPos;

            // Comprobar colisión con comida (si existe)
            if (food != null && snake[0].Bounds.IntersectsWith(food.Bounds))
            {
                score++;
                lblScore.Text = $"Puntaje: {score}";
                PictureBox newSegment = new PictureBox
                {
                    BackColor = Color.LimeGreen,
                    Size = new Size(segmentSize, segmentSize),
                    Location = snake[snake.Count - 1].Location
                };
                snake.Add(newSegment);
                gameArea.Controls.Add(newSegment);
                CreateFood();
            }
        }

        /// <summary>
        /// Verifica colisiones con paredes y consigo misma.
        /// </summary>
        private void CheckCollision()
        {
            if (snake.Count == 0) return;

            Point headPos = snake[0].Location;
            if (headPos.X < 0 || headPos.X >= gameArea.Width ||
                headPos.Y < 0 || headPos.Y >= gameArea.Height)
            {
                EndGame();
                return;
            }

            for (int i = 1; i < snake.Count; i++)
            {
                if (snake[0].Location == snake[i].Location)
                {
                    EndGame();
                    return;
                }
            }
        }

        /// <summary>
        /// Termina el juego y muestra mensaje y tabla de resultados.
        /// </summary>
        private void EndGame()
        {
            gameTimer.Stop();
            timeTimer.Stop();
            SaveResult();
            MessageBox.Show($"Perdiste. Puntaje final: {score}", "Snake", MessageBoxButtons.OK, MessageBoxIcon.Information);
            ShowResultsTable();
            btnStart.Visible = true;
        }

        /// <summary>
        /// Evento de timer para contar el tiempo.
        /// </summary>
        private void TimeTimer_Tick(object sender, EventArgs e)
        {
            time++;
            lblTime.Text = $"Tiempo: {time}";
        }

        /// <summary>
        /// Controla el cambio de dirección con las flechas.
        /// </summary>
        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Up:
                    if (direction != "Down") direction = "Up";
                    break;
                case Keys.Down:
                    if (direction != "Up") direction = "Down";
                    break;
                case Keys.Left:
                    if (direction != "Right") direction = "Left";
                    break;
                case Keys.Right:
                    if (direction != "Left") direction = "Right";
                    break;
            }
        }

        // =================== SISTEMA DE JUGADORES Y RESULTADOS ===================

        /// <summary>
        /// Estructura para guardar resultados de partidas.
        /// </summary>
        private class GameResult
        {
            public string Player { get; set; }
            public int Score { get; set; }
            public int Time { get; set; }
            public string Date { get; set; }
        }

        /// <summary>
        /// Guarda el resultado actual en el archivo y en la lista.
        /// </summary>
        private void SaveResult()
        {
            var result = new GameResult
            {
                Player = playerName,
                Score = score,
                Time = time,
                Date = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            };
            lastSavedDate = result.Date;
            results.Add(result);
            SaveResultsToFile();
        }

        /// <summary>
        /// Guarda todos los resultados en el archivo CSV.
        /// </summary>
        private void SaveResultsToFile()
        {
            try
            {
                using (var sw = new StreamWriter(resultsFile, false))
                {
                    foreach (var r in results)
                    {
                        sw.WriteLine($"{r.Player},{r.Score},{r.Time},{r.Date}");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al guardar resultados: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Carga los resultados desde el archivo CSV.
        /// </summary>
        private void LoadResults()
        {
            results.Clear();
            try
            {
                if (!File.Exists(resultsFile))
                {
                    File.Create(resultsFile).Close();
                    return;
                }

                foreach (var line in File.ReadAllLines(resultsFile))
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    var parts = line.Split(',');
                    if (parts.Length == 4)
                    {
                        int parsedScore, parsedTime;
                        int.TryParse(parts[1], out parsedScore);
                        int.TryParse(parts[2], out parsedTime);
                        results.Add(new GameResult
                        {
                            Player = parts[0],
                            Score = parsedScore,
                            Time = parsedTime,
                            Date = parts[3]
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar resultados: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// Muestra la tabla de mejores resultados ordenada y resalta el resultado actual.
        /// </summary>
        private void ShowResultsTable()
        {
            LoadResults();
            dgvResults.Rows.Clear();
            var ordered = results.OrderByDescending(r => r.Score).ThenBy(r => r.Time).ToList();
            int highlightRow = -1;
            for (int i = 0; i < ordered.Count; i++)
            {
                int idx = dgvResults.Rows.Add(ordered[i].Player, ordered[i].Score, ordered[i].Time, ordered[i].Date);
                if (!string.IsNullOrEmpty(lastSavedDate) &&
                    ordered[i].Player == playerName && ordered[i].Score == score && ordered[i].Time == time && ordered[i].Date == lastSavedDate)
                {
                    highlightRow = idx;
                }
            }
            // Centrar la tabla y el título en el formulario principal
            dgvResults.Left = (this.ClientSize.Width - dgvResults.Width) / 2;
            dgvResults.Top = (this.ClientSize.Height - dgvResults.Height) / 2;
            lblTablaResultados.Left = dgvResults.Left;
            lblTablaResultados.Top = dgvResults.Top - 40;
            lblTablaResultados.Visible = true;
            dgvResults.Visible = true;
            if (highlightRow >= 0)
            {
                dgvResults.Rows[highlightRow].DefaultCellStyle.BackColor = Color.Yellow;
                dgvResults.Rows[highlightRow].DefaultCellStyle.Font = new Font(dgvResults.Font, FontStyle.Bold);
                dgvResults.FirstDisplayedScrollingRowIndex = highlightRow;
            }
        }

        /// <summary>
        /// InputBox simple para pedir el nombre del jugador.
        /// </summary>
        public static string InputBox(string prompt, string title)
        {
            Form form = new Form();
            Label label = new Label();
            TextBox textBox = new TextBox();
            Button buttonOk = new Button();
            form.Text = title;
            label.Text = prompt;
            label.AutoSize = true;
            textBox.Width = 200;
            buttonOk.Text = "OK";
            buttonOk.DialogResult = DialogResult.OK;
            label.SetBounds(10, 10, 380, 20);
            textBox.SetBounds(10, 40, 380, 30);
            buttonOk.SetBounds(150, 80, 100, 30);
            form.ClientSize = new Size(400, 120);
            form.Controls.AddRange(new Control[] { label, textBox, buttonOk });
            form.AcceptButton = buttonOk;
            form.StartPosition = FormStartPosition.CenterParent;
            if (form.ShowDialog() == DialogResult.OK)
            {
                return textBox.Text;
            }
            return "";
        }
    }
}

