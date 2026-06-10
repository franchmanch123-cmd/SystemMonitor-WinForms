using System;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Drawing;

namespace Practic_IS_21.AnnaMedkova
{
    public partial class Form1 : Form
    {
        private readonly DatabaseHelper dbHelper;
        private System.Windows.Forms.Timer timerCpuRam;
        private System.Windows.Forms.Timer timerProcesses;
        private bool isMonitoring = true;

        // Массивы для хранения истории точек (последние 35 замеров)
        private readonly List<double> cpuHistory = new List<double>();
        private readonly List<double> ramHistory = new List<double>();
        private readonly int maxPoints = 35;

        private int totalProcessesCount = 0;
        private double currentCpu = 0;
        private long currentRam = 0;

        // Элементы нового интерфейса
        private Panel panelCpuCanvas; // Холст для рисования CPU
        private Panel panelRamCanvas; // Холст для рисования RAM
        private Panel panelInfo;
        private Label lblCpuStatus;
        private Label lblRamStatus;
        private Label lblProcessesCount;
        private Label lblTimeStatus;
        private DataGridView dgvProcesses;
        private Button btnKillProcess;
        private Button btnSaveSnapshot;
        private Button btnStartStop;
        private StatusStrip statusStrip1;
        private ToolStripStatusLabel statusLabel;

        public Form1()
        {
            InitializeComponent();
            BuildNewInterface(); // Собираем стабильный интерфейс
            dbHelper = new DatabaseHelper();
            SetupTimers();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            RefreshProcessGrid();
            UpdateSystemMetrics();
        }

        // Создание кастомного графического интерфейса с собственным рендерингом линий
        private void BuildNewInterface()
        {
            this.Size = new Size(820, 540);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Text = "Системный монитор ресурсов (Профессиональный)";

            // Подписи над графиками
            Label lblCpuTitle = new Label { Text = "Загрузка CPU (%)", Location = new Point(12, 10), AutoSize = true, Font = new Font("Arial", 9, FontStyle.Bold) };
            Label lblRamTitle = new Label { Text = "Использование RAM (MB)", Location = new Point(408, 10), AutoSize = true, Font = new Font("Arial", 9, FontStyle.Bold) };
            this.Controls.AddRange(new Control[] { lblCpuTitle, lblRamTitle });

            // Панель-холст для CPU (Зеленая сетка)
            panelCpuCanvas = new Panel { Location = new Point(12, 30), Size = new Size(380, 180), BackColor = Color.Black, BorderStyle = BorderStyle.Fixed3D };
            panelCpuCanvas.Paint += PanelCpuCanvas_Paint; // Привязка кастомного рисования
            this.Controls.Add(panelCpuCanvas);

            // Панель-холст для RAM (Синяя сетка)
            panelRamCanvas = new Panel { Location = new Point(408, 30), Size = new Size(380, 180), BackColor = Color.Black, BorderStyle = BorderStyle.Fixed3D };
            panelRamCanvas.Paint += PanelRamCanvas_Paint; // Привязка кастомного рисования
            this.Controls.Add(panelRamCanvas);

            // Информационная панель (Слева)
            panelInfo = new Panel { Location = new Point(12, 235), Size = new Size(250, 170), BorderStyle = BorderStyle.FixedSingle };
            lblCpuStatus = new Label { Text = "CPU: 0 %", Location = new Point(15, 15), AutoSize = true, Font = new Font("Arial", 11, FontStyle.Bold), ForeColor = Color.DarkGreen };
            lblRamStatus = new Label { Text = "RAM: 0 MB", Location = new Point(15, 55), AutoSize = true, Font = new Font("Arial", 11, FontStyle.Bold), ForeColor = Color.DarkBlue };
            lblProcessesCount = new Label { Text = "Всего процессов: 0", Location = new Point(15, 95), AutoSize = true, Font = new Font("Arial", 10, FontStyle.Bold) };


            lblTimeStatus = new Label { Text = "Время: 00:00:00", Location = new Point(15, 135), AutoSize = true, Font = new Font("Arial", 10, FontStyle.Italic) };
            panelInfo.Controls.AddRange(new Control[] { lblCpuStatus, lblRamStatus, lblProcessesCount, lblTimeStatus });
            this.Controls.Add(panelInfo);

            // Таблица процессов (Справа)
            dgvProcesses = new DataGridView
            {
                Location = new Point(278, 235),
                Size = new Size(510, 170),
                ReadOnly = true,
                AllowUserToAddRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BackgroundColor = Color.White
            };
            this.Controls.Add(dgvProcesses);

            // Кнопка Kill Process
            btnKillProcess = new Button
            {
                Text = "Kill Process",
                Location = new Point(12, 420),
                Size = new Size(140, 35),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.Red,
                Font = new Font("Arial", 9, FontStyle.Bold)
            };
            btnKillProcess.Click += btnKillProcess_Click;
            this.Controls.Add(btnKillProcess);

            // Кнопка Save Snapshot
            btnSaveSnapshot = new Button { Text = "Save Snapshot", Location = new Point(170, 420), Size = new Size(140, 35) };
            btnSaveSnapshot.Click += btnSaveSnapshot_Click;
            this.Controls.Add(btnSaveSnapshot);

            
            btnStartStop = new Button { Text = "Stop Monitoring", Location = new Point(328, 420), Size = new Size(140, 35) };
            btnStartStop.Click += btnStartStop_Click;
            this.Controls.Add(btnStartStop);

            // Статус бар
            statusStrip1 = new StatusStrip();
            statusLabel = new ToolStripStatusLabel { Text = "Загрузка..." };
            statusStrip1.Items.Add(statusLabel);
            this.Controls.Add(statusStrip1);
        }

        private void SetupTimers()
        {
            timerCpuRam = new System.Windows.Forms.Timer { Interval = 1000 };
            timerCpuRam.Tick += TimerCpuRam_Tick;
            timerCpuRam.Start();

            timerProcesses = new System.Windows.Forms.Timer { Interval = 2000 };
            timerProcesses.Tick += TimerProcesses_Tick;
            timerProcesses.Start();

            statusLabel.Text = "Статус: Мониторинг активен";
        }

        private void TimerCpuRam_Tick(object sender, EventArgs e)
        {
            UpdateSystemMetrics();
        }

        private void TimerProcesses_Tick(object sender, EventArgs e)
        {
            RefreshProcessGrid();
        }

        private void UpdateSystemMetrics()
        {
            currentCpu = SystemMonitor.GetCpuUsage();
            currentRam = SystemMonitor.GetRamUsage();

            lblCpuStatus.Text = $"CPU: {currentCpu} %";
            lblRamStatus.Text = $"RAM: {currentRam} MB";
            lblTimeStatus.Text = $"Время: {DateTime.Now.ToLongTimeString()}";

           
            cpuHistory.Add(currentCpu);
            if (cpuHistory.Count > maxPoints) cpuHistory.RemoveAt(0);

            ramHistory.Add(currentRam);
            if (ramHistory.Count > maxPoints) ramHistory.RemoveAt(0);

            
            panelCpuCanvas.Invalidate();
            panelRamCanvas.Invalidate();
        }

       
        private void PanelCpuCanvas_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            
            Pen gridPen = new Pen(Color.FromArgb(40, Color.Green), 1);
            for (int x = 0; x < panelCpuCanvas.Width; x += 30) g.DrawLine(gridPen, x, 0, x, panelCpuCanvas.Height);
            for (int y = 0; y < panelCpuCanvas.Height; y += 30) g.DrawLine(gridPen, 0, y, panelCpuCanvas.Width, y);

            if (cpuHistory.Count < 2) return;

            
            Pen linePen = new Pen(Color.LimeGreen, 2);
            float stepX = (float)panelCpuCanvas.Width / (maxPoints - 1);

            for (int i = 0; i < cpuHistory.Count - 1; i++)
            {
                float x1 = i * stepX;
                float y1 = panelCpuCanvas.Height - (float)(cpuHistory[i] / 100.0 * panelCpuCanvas.Height);
                float x2 = (i + 1) * stepX;
                float y2 = panelCpuCanvas.Height - (float)(cpuHistory[i + 1] / 100.0 * panelCpuCanvas.Height);

                g.DrawLine(linePen, x1, y1, x2, y2);
            }
        }

        // МДК.01.04: Собственное рисование графика RAM (Синяя линия)
        private void PanelRamCanvas_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            // Рисуем фоновую сетку
            Pen gridPen = new Pen(Color.FromArgb(40, Color.Blue), 1);
            for (int x = 0; x < panelRamCanvas.Width; x += 30) g.DrawLine(gridPen, x, 0, x, panelRamCanvas.Height);
            for (int y = 0; y < panelRamCanvas.Height; y += 30) g.DrawLine(gridPen, 0, y, panelRamCanvas.Width, y);

            if (ramHistory.Count < 2) return;

            Pen linePen = new Pen(Color.DodgerBlue, 2);
            float stepX = (float)panelRamCanvas.Width / (maxPoints - 1);
            double maxRamValue = 8192; // За основу берем 8 ГБ максимальной шкалы

            for (int i = 0; i < ramHistory.Count - 1; i++)
            {
                float x1 = i * stepX;
                float y1 = panelRamCanvas.Height - (float)(ramHistory[i] / maxRamValue * panelRamCanvas.Height);
                float x2 = (i + 1) * stepX;
                float y2 = panelRamCanvas.Height - (float)(ramHistory[i + 1] / maxRamValue * panelRamCanvas.Height);

                // Ограничитель, чтобы линия не улетала за границы экрана
                if (y1 < 0) y1 = 0; if (y2 < 0) y2 = 0;

                g.DrawLine(linePen, x1, y1, x2, y2);
            }
        }

        private void RefreshProcessGrid()
        {
            List<ProcessInfo> processes = SystemMonitor.GetRunningProcesses();
            totalProcessesCount = processes.Count;
            lblProcessesCount.Text = $"Всего процессов: {totalProcessesCount}";

            dgvProcesses.DataSource = null;
            dgvProcesses.DataSource = processes;

            if (dgvProcesses.Columns.Count > 0)
            {
                dgvProcesses.Columns["Name"].HeaderText = "Process Name";
                dgvProcesses.Columns["Pid"].HeaderText = "PID";
                dgvProcesses.Columns["Memory"].HeaderText = "Memory (MB)";
                dgvProcesses.AutoResizeColumns();
            }
        }

        private void btnStartStop_Click(object sender, EventArgs e)
        {
            if (isMonitoring)
            {
                timerCpuRam.Stop();
                timerProcesses.Stop();
                btnStartStop.Text = "Start Monitoring";
                statusLabel.Text = "Статус: На паузе";
            }
            else
            {
                timerCpuRam.Start();
                timerProcesses.Start();
                btnStartStop.Text = "Stop Monitoring";
                statusLabel.Text = "Статус: Мониторинг активен";
            }
            isMonitoring = !isMonitoring;
        }

        private void btnSaveSnapshot_Click(object sender, EventArgs e)
        {
            try
            {
                dbHelper.SaveSnapshot(currentCpu, currentRam, totalProcessesCount);
                MessageBox.Show("Снимок сохранен в базу SQLite!", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)


            {
                MessageBox.Show($"Ошибка БД: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnKillProcess_Click(object sender, EventArgs e)
        {
            if (dgvProcesses.CurrentRow == null)
            {
                MessageBox.Show("Выберите процесс в таблице!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ProcessInfo selectedProcess = (ProcessInfo)dgvProcesses.CurrentRow.DataBoundItem;

            var dialogResult = MessageBox.Show(
                $"Вы уверены, что хотите завершить процесс {selectedProcess.Name} (PID: {selectedProcess.Pid})?",
                "Подтверждение",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (dialogResult == DialogResult.Yes)
            {
                try
                {
                    SystemMonitor.KillProcessById(selectedProcess.Pid);
                    MessageBox.Show("Процесс завершен.", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    RefreshProcessGrid();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка доступа: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}