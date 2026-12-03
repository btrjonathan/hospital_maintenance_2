using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace HospitalMaintenanceSystem
{
    // This version builds every screen in C#.
    // You do not need to create or edit separate UserControls yet.
    public partial class MainForm : Form
    {
        private readonly List<MaintenanceJob> jobs = new List<MaintenanceJob>();
        private MaintenanceJob selectedJob;

        private System.Windows.Forms.Timer jobTimer;
        private DateTime timerStartedAt;

        private Label timerLabel;
        private TextBox notesBox;
        private PictureBox photoPreview;
        private string selectedPhotoPath;

        private readonly Color navy = Color.FromArgb(24, 49, 83);
        private readonly Color red = Color.FromArgb(255, 0, 0);
        private readonly Color blue = Color.FromArgb(40, 120, 208);
        private readonly Color page = Color.FromArgb(243, 245, 248);
        private readonly Color green = Color.FromArgb(38, 155, 105);

        public MainForm()
        {
            // We build the interface here, so InitializeComponent() is not needed.
            Text = "Hospital Maintenance System";

            StartPosition = FormStartPosition.CenterScreen;

            ClientSize = new Size(1280, 800);

            FormBorderStyle = FormBorderStyle.FixedSingle;

            MaximizeBox = false;

            BackColor = page;
            Font = new Font("Segoe UI", 11);

            LoadSampleJobs();

            jobTimer = new System.Windows.Forms.Timer();
            jobTimer.Interval = 1000;
            jobTimer.Tick += (sender, e) => UpdateTimerLabel();

            ShowLogin();
        }

        private void LoadSampleJobs()
        {
            jobs.Add(new MaintenanceJob(
                "JOB-1024", "Water leakage in ICU",
                "Water leakage detected near the ICU washbasin. Water is accumulating on the floor and may create a slipping hazard.",
                "ICU - Floor 2, Block A", "High", DateTime.Now.AddHours(-2)));

            jobs.Add(new MaintenanceJob(
                "JOB-1025", "Faulty corridor lighting",
                "Three corridor lights are not functioning. Please inspect the fittings and replace faulty components.",
                "Block B - Floor 1", "Medium", DateTime.Now.AddHours(-1)));

            jobs.Add(new MaintenanceJob(
                "JOB-1026", "Door handle replacement",
                "The door handle is loose and needs to be repaired or replaced.",
                "Administration - Floor 3", "Low", DateTime.Now.AddMinutes(-35)));

            jobs.Add(new MaintenanceJob(
                "JOB-1027", "Air conditioning not cooling",
                "The waiting area air conditioning unit is running but not cooling properly.",
                "Outpatient Department - Floor 1", "Medium", DateTime.Now.AddMinutes(-20)));
        }

        private void ShowLogin()
        {
            Panel pagePanel = CreatePage();

            Panel card = CreateCard(430, 480);

            // Centre the login card relative to its actual container.
            Action centerCard = () =>
            {
                card.Location = new Point(
                    (pagePanel.ClientSize.Width - card.Width) / 2,
                    (pagePanel.ClientSize.Height - card.Height) / 2
                );
            };

            // Recalculate position whenever the window changes size.
            pagePanel.Resize += (sender, e) =>
            {
                centerCard();
            };

            Label icon = MakeLabel("✚", 34, navy, true);
            icon.TextAlign = ContentAlignment.MiddleCenter;
            icon.SetBounds(30, 28, 370, 55);

            Label title = MakeLabel(
                "HOSPITAL MAINTENANCE", 21, navy, true);
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.SetBounds(25, 90, 380, 40);

            Label subtitle = MakeLabel(
                "Technician Portal", 11, Color.DimGray);
            subtitle.TextAlign = ContentAlignment.MiddleCenter;
            subtitle.SetBounds(25, 132, 380, 28);

            Label userLabel = MakeLabel(
                "Username", 11, navy, true);
            userLabel.SetBounds(45, 190, 340, 25);

            TextBox username = new TextBox
            {
                Font = new Font("Segoe UI", 13)
            };
            username.SetBounds(45, 218, 340, 42);

            Label passLabel = MakeLabel(
                "Password", 11, navy, true);
            passLabel.SetBounds(45, 275, 340, 25);

            TextBox password = new TextBox
            {
                Font = new Font("Segoe UI", 13),
                UseSystemPasswordChar = true
            };
            password.SetBounds(45, 303, 340, 42);

            CheckBox showPassword = new CheckBox
            {
                Text = "Show password",
                AutoSize = true,
                Location = new Point(45, 353)
            };

            showPassword.CheckedChanged += (sender, e) =>
            {
                password.UseSystemPasswordChar =
                    !showPassword.Checked;
            };

            Button login = MakeButton(
                "LOGIN", blue, Color.White);
            login.SetBounds(45, 395, 340, 52);

            login.Click += (sender, e) =>
            {
                if (string.IsNullOrWhiteSpace(username.Text) ||
                    string.IsNullOrWhiteSpace(password.Text))
                {
                    MessageBox.Show(
                        "Please enter both username and password.");
                    return;
                }

                if (username.Text.Trim() == "technician" &&
                    password.Text == "1234")
                {
                    ShowDashboard();
                }
                else
                {
                    MessageBox.Show(
                        "Incorrect username or password.");
                    password.Clear();
                    password.Focus();
                }
            };

            Label hint = MakeLabel(
                "Demo login: technician | Password: 1234",
                9, Color.Gray);
            hint.TextAlign = ContentAlignment.MiddleCenter;
            hint.SetBounds(25, 450, 380, 22);

            card.Controls.AddRange(new Control[]
            {
        icon, title, subtitle, userLabel, username,
        passLabel, password, showPassword, login, hint
            });

            pagePanel.Controls.Add(card);

            // Centre after the card has been added.
            centerCard();

            SetScreen(pagePanel);
        }

        private void Logout()
        {
            DialogResult result = MessageBox.Show(
                "Are you sure you want to log out?",
                "Confirm Logout",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                jobTimer.Stop();
                selectedJob = null;
                selectedPhotoPath = null;
                timerLabel = null;

                ShowLogin();
            }
        }

        private void ShowDashboard()
        {
            Panel pagePanel = CreatePage();
            AddHeader(pagePanel, "HOSPITAL MAINTENANCE", "Welcome, Technician",
            () => Logout(), "LOG OUT");

            Label heading = MakeLabel("My Assigned Jobs", 23, navy, true);
            heading.SetBounds(35, 105, 700, 40);
            pagePanel.Controls.Add(heading);

            int assigned = jobs.Count(j => j.Status != "Completed");
            int completed = jobs.Count(j => j.Status == "Completed");
            int high = jobs.Count(j => j.Priority == "High" && j.Status != "Completed");

            AddSummaryCard(pagePanel, "ASSIGNED", assigned.ToString(), blue, 35);
            AddSummaryCard(pagePanel, "HIGH PRIORITY", high.ToString(), Color.Firebrick, 255);
            AddSummaryCard(pagePanel, "COMPLETED", completed.ToString(), green, 475);

            FlowLayoutPanel list = new FlowLayoutPanel
            {
                Location = new Point(35, 260),
                Size = new Size(ClientSize.Width - 90, ClientSize.Height - 310),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = page,
                Padding = new Padding(0, 5, 10, 5)
            };

            foreach (MaintenanceJob job in jobs.OrderBy(j => PriorityOrder(j.Priority)))
            {
                Panel card = new Panel
                {
                    Size = new Size(Math.Max(650, list.ClientSize.Width - 35), 118),
                    BackColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle,
                    Margin = new Padding(0, 0, 0, 12)
                };

                Label id = MakeLabel(job.JobId, 10, Color.DimGray, true);
                id.SetBounds(18, 10, 150, 22);

                Label title = MakeLabel(job.Title, 15, navy, true);
                title.SetBounds(18, 33, 520, 28);

                Label details = MakeLabel(
                    $"Location: {job.Location}     Reported: {job.ReportedTime:dd MMM, hh:mm tt}",
                    10, Color.DimGray);
                details.SetBounds(18, 66, 650, 24);

                Label status = MakeLabel("Status: " + job.Status, 10, Color.DimGray, true);
                status.SetBounds(18, 91, 250, 20);

                Label priority = MakeLabel(job.Priority.ToUpper() + " PRIORITY", 9,
                    PriorityColor(job.Priority), true);
                priority.TextAlign = ContentAlignment.MiddleCenter;
                priority.SetBounds(690, 18, 125, 28);

                Button view = MakeButton(job.Status == "Completed" ? "VIEW JOB" : "VIEW JOB",
                    blue, Color.White);
                view.SetBounds(680, 58, 145, 45);
                view.Click += (sender, e) =>
                {
                    selectedJob = job;
                    ShowJobDetails();
                };

                card.Controls.AddRange(new Control[] { id, title, details, status, priority, view });
                list.Controls.Add(card);
            }

            pagePanel.Controls.Add(list);
            SetScreen(pagePanel);
        }

        private void ShowJobDetails()
        {
            if (selectedJob == null) return;

            Panel pagePanel = CreatePage();
            AddHeader(pagePanel, "JOB DETAILS", selectedJob.JobId, () => ShowDashboard());

            Label title = MakeLabel(selectedJob.Title, 24, navy, true);
            title.SetBounds(40, 105, 850, 42);

            Label priority = MakeLabel("PRIORITY: " + selectedJob.Priority.ToUpper(),
                12, PriorityColor(selectedJob.Priority), true);
            priority.SetBounds(42, 155, 400, 28);

            Label descriptionHeading = MakeLabel("Fault description", 13, navy, true);
            descriptionHeading.SetBounds(42, 210, 300, 28);

            Label description = MakeLabel(selectedJob.Description, 12, Color.FromArgb(45, 55, 65));
            description.SetBounds(42, 242, 850, 75);
            description.MaximumSize = new Size(850, 0);

            Label locationHeading = MakeLabel("Exact location", 13, navy, true);
            locationHeading.SetBounds(42, 345, 300, 28);

            Label location = MakeLabel("📍  " + selectedJob.Location, 13, Color.FromArgb(45, 55, 65));
            location.SetBounds(42, 378, 850, 32);

            Panel map = new Panel
            {
                Bounds = new Rectangle(42, 425, 600, 145),
                BackColor = Color.FromArgb(225, 233, 238),
                BorderStyle = BorderStyle.FixedSingle
            };
            Label mapText = MakeLabel("HOSPITAL FLOOR PLAN PLACEHOLDER", 14, navy, true);
            mapText.Dock = DockStyle.Fill;
            mapText.TextAlign = ContentAlignment.MiddleCenter;
            map.Controls.Add(mapText);

            Label reported = MakeLabel(
                $"Reported: {selectedJob.ReportedTime:dd MMM yyyy, hh:mm tt}",
                10, Color.DimGray);
            reported.SetBounds(680, 430, 400, 25);

            Button start = MakeButton(
                selectedJob.Status == "Completed" ? "JOB COMPLETED" :
                selectedJob.StartedAt == null ? "START JOB" : "RESUME JOB",
                green, Color.White);
            start.SetBounds(680, 490, 220, 58);
            start.Enabled = selectedJob.Status != "Completed";
            start.Click += (sender, e) =>
            {
                if (selectedJob.Status == "Completed") return;
                if (selectedJob.StartedAt == null)
                    selectedJob.StartedAt = DateTime.Now;

                selectedJob.Status = "In Progress";
                timerStartedAt = DateTime.Now;
                ShowActiveJob();
            };

            pagePanel.Controls.AddRange(new Control[]
            {
                title, priority, descriptionHeading, description,
                locationHeading, location, map, reported, start
            });
            SetScreen(pagePanel);
        }

        private void ShowActiveJob()
        {
            if (selectedJob == null) return;

            jobTimer.Stop();

            Panel pagePanel = CreatePage();
            AddHeader(pagePanel, "ACTIVE MAINTENANCE", selectedJob.JobId,
    () => ConfirmLeaveActiveJob());

            Label title = MakeLabel(selectedJob.Title, 22, navy, true);
            title.SetBounds(40, 120, 850, 42);

            Label location = MakeLabel("Location: " + selectedJob.Location, 12, Color.DimGray);
            location.SetBounds(42, 170, 850, 28);

            Label timerHeading = MakeLabel("ELAPSED TIME", 12, Color.DimGray, true);
            timerHeading.TextAlign = ContentAlignment.MiddleCenter;
            timerHeading.SetBounds(350, 260, 500, 30);

            timerLabel = MakeLabel("00:00:00", 42, navy, true);
            timerLabel.TextAlign = ContentAlignment.MiddleCenter;
            timerLabel.SetBounds(300, 300, 600, 85);

            Label status = MakeLabel("●  IN PROGRESS", 12, green, true);
            status.TextAlign = ContentAlignment.MiddleCenter;
            status.SetBounds(350, 390, 500, 30);

            Button complete = MakeButton("STOP TIMER & COMPLETE", green, Color.White);
            complete.SetBounds(390, 475, 420, 65);
            complete.Click += (sender, e) =>
            {
                UpdateElapsedTime();
                jobTimer.Stop();

                DialogResult answer = MessageBox.Show(
                    "Stop the timer and continue to the completion form?",
                    "Confirm",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (answer == DialogResult.Yes)
                {
                    ShowCompleteJob();
                }
                else
                {
                    timerStartedAt = DateTime.Now;
                    jobTimer.Start();
                }
            };

            pagePanel.Controls.AddRange(new Control[]
            {
                title, location, timerHeading, timerLabel, status, complete
            });

            SetScreen(pagePanel);
            UpdateTimerLabel();
            jobTimer.Start();
        }

        private void ShowCompleteJob()
        {
            if (selectedJob == null) return;

            jobTimer.Stop();

            Panel pagePanel = CreatePage();
            AddHeader(pagePanel, "COMPLETE JOB", selectedJob.JobId,
                () => ShowActiveJob());

            Label title = MakeLabel(selectedJob.Title, 21, navy, true);
            title.SetBounds(40, 105, 900, 40);

            Label duration = MakeLabel("Recorded work time: " + GetCurrentDuration().ToString(@"hh\:mm\:ss"),
                12, Color.DimGray);
            duration.SetBounds(42, 150, 600, 28);

            Label notesHeading = MakeLabel("Work completion notes (optional)", 12, navy, true);
            notesHeading.SetBounds(42, 205, 500, 25);

            notesBox = new TextBox
            {
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Segoe UI", 11),
                Bounds = new Rectangle(42, 235, 650, 115)
            };
            notesBox.Text = selectedJob.Notes;

            Label photoHeading = MakeLabel("Evidence photograph (optional)", 12, navy, true);
            photoHeading.SetBounds(42, 380, 500, 25);

            photoPreview = new PictureBox
            {
                Bounds = new Rectangle(42, 415, 190, 125),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White
            };

            if (!string.IsNullOrWhiteSpace(selectedJob.PhotoPath) && File.Exists(selectedJob.PhotoPath))
            {
                using (Image img = Image.FromFile(selectedJob.PhotoPath))
                {
                    photoPreview.Image = new Bitmap(img);
                }
                selectedPhotoPath = selectedJob.PhotoPath;
            }

            Button addPhoto = MakeButton("ADD PHOTO", blue, Color.White);
            addPhoto.SetBounds(255, 450, 160, 48);
            addPhoto.Click += (sender, e) => ChoosePhoto();

            Button submit = MakeButton("SUBMIT JOB", green, Color.White);
            // Keep the action buttons beside the evidence area.
            // Do not anchor them: this screen uses a fixed 1280 x 800 layout.
            submit.SetBounds(500, 415, 260, 60);
            submit.Click += (sender, e) =>
            {
                DialogResult answer = MessageBox.Show(
                    "Submit this job as completed?",
                    "Final confirmation",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (answer != DialogResult.Yes) return;

                selectedJob.Notes = notesBox.Text;
                selectedJob.PhotoPath = selectedPhotoPath;
                selectedJob.AccumulatedTime = GetCurrentDuration();
                selectedJob.CompletedAt = DateTime.Now;
                selectedJob.Status = "Completed";

                MessageBox.Show("The job has been marked as completed.",
                    "Submission successful", MessageBoxButtons.OK, MessageBoxIcon.Information);

                selectedPhotoPath = null;
                ShowDashboard();
            };

            Button cancel = MakeButton("BACK TO ACTIVE JOB", Color.White, navy);
            cancel.FlatAppearance.BorderColor = Color.LightGray;
            cancel.SetBounds(780, 415, 260, 60);
            cancel.Click += (sender, e) => ShowActiveJob();

            pagePanel.Controls.AddRange(new Control[]
            {
                title, duration, notesHeading, notesBox, photoHeading,
                photoPreview, addPhoto, submit, cancel
            });
            SetScreen(pagePanel);
        }

        private void ChoosePhoto()
        {
            using (OpenFileDialog dialog = new OpenFileDialog
            {
                Title = "Select completion photograph",
                Filter = "Image files|*.jpg;*.jpeg;*.png;*.bmp"
            })
            {
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    selectedPhotoPath = dialog.FileName;
                    using (Image img = Image.FromFile(selectedPhotoPath))
                    {
                        if (photoPreview.Image != null)
                            photoPreview.Image.Dispose();

                        photoPreview.Image = new Bitmap(img);
                    }
                }
            }
        }

        private TimeSpan GetCurrentDuration()
        {
            if (selectedJob == null) return TimeSpan.Zero;

            if (jobTimer.Enabled)
                return selectedJob.AccumulatedTime + (DateTime.Now - timerStartedAt);

            return selectedJob.AccumulatedTime;
        }

        private void UpdateElapsedTime()
        {
            if (selectedJob == null || !jobTimer.Enabled) return;
            selectedJob.AccumulatedTime += DateTime.Now - timerStartedAt;
            timerStartedAt = DateTime.Now;
        }

        private void UpdateTimerLabel()
        {
            if (timerLabel == null || selectedJob == null) return;
            timerLabel.Text = GetCurrentDuration().ToString(@"hh\:mm\:ss");
        }

        private Panel CreatePage()
        {
            return new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = page,
                Padding = new Padding(25)
            };
        }

        private Panel CreateCard(int width, int height)
        {
            return new Panel
            {
                Size = new Size(width, height),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Anchor = AnchorStyles.None
            };
        }

        private void SetScreen(Control screen)
        {
            Controls.Clear();
            screen.Dock = DockStyle.Fill;
            Controls.Add(screen);
            screen.BringToFront();
        }


        private void AddHeader(
    Panel parent,
    string heading,
    string subheading,
    Action backAction,
    string buttonText = "BACK")
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 82,
                BackColor = Color.White
            };

            Label title = MakeLabel(heading, 17, navy, true);
            title.SetBounds(35, 12, 700, 30);

            Label subtitle = MakeLabel(subheading, 10, Color.DimGray);
            subtitle.SetBounds(36, 44, 700, 22);

            Button actionButton = MakeButton(buttonText, Color.White, red);
            actionButton.Size = new Size(120, 45);

            // Force visible colors regardless of MakeButton's parameter order:
            // navy button, white text, so it stands out on the white header.
            actionButton.BackColor = red;
            actionButton.ForeColor = Color.White;
            actionButton.FlatStyle = FlatStyle.Flat;
            actionButton.FlatAppearance.BorderSize = 0;
            actionButton.Visible = true;

            // Keep the button pinned to the top-right when the header resizes.
            actionButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            actionButton.Click += (sender, e) =>
            {
                backAction?.Invoke();
            };

            // Keep the labels from stretching under the button.
            title.AutoSize = false;
            subtitle.AutoSize = false;

            Action layoutHeader = () =>
            {
                int buttonLeft = header.ClientSize.Width - actionButton.Width - 30;
                actionButton.Location = new Point(buttonLeft, 18);

                // Labels stop 20px before the button (minimum width of 100).
                int maxLabelWidth = Math.Max(100, buttonLeft - 20 - 35);
                title.Width = maxLabelWidth;
                subtitle.Width = maxLabelWidth;
            };

            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(actionButton);

            header.Resize += (sender, e) => layoutHeader();

            parent.Controls.Add(header);
            header.BringToFront();

            // Button is added last, so it is drawn behind the labels by default.
            // Bring it to the front within the header.
            actionButton.BringToFront();

            // Run once now that the header is parented and has a real width.
            layoutHeader();
        }


        private void AddSummaryCard(Panel parent, string heading, string value, Color accent, int x)
        {
            Panel card = new Panel
            {
                Bounds = new Rectangle(x, 165, 195, 75),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            Label number = MakeLabel(value, 22, accent, true);
            number.SetBounds(12, 8, 65, 35);

            Label label = MakeLabel(heading, 9, Color.DimGray, true);
            label.SetBounds(80, 15, 105, 25);

            card.Controls.AddRange(new Control[] { number, label });
            parent.Controls.Add(card);
        }

        private Label MakeLabel(string text, float size, Color color, bool bold = false)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = color,
                AutoSize = false
            };
        }

        private Button MakeButton(string text, Color background, Color foreground)
        {
            Button button = new Button
            {
                Text = text,
                BackColor = background,
                ForeColor = foreground,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderSize = background == Color.White ? 1 : 0;
            button.FlatAppearance.BorderColor = Color.LightGray;
            return button;
        }

        private int PriorityOrder(string priority)
        {
            return priority == "High" ? 0 : priority == "Medium" ? 1 : 2;
        }

        private Color PriorityColor(string priority)
        {
            return priority == "High" ? Color.Firebrick :
                   priority == "Medium" ? Color.DarkOrange : green;
        }

        private void ConfirmLeaveActiveJob()
        {
            DialogResult result = MessageBox.Show(
                "The maintenance timer is currently running.\n\n" +
                "Leaving this screen will stop the timer. Do you want to continue?",
                "Confirm Exit",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning
            );

            if (result == DialogResult.Yes)
            {
                UpdateElapsedTime();
                jobTimer.Stop();
                timerLabel = null;

                ShowJobDetails();
            }
        }
    }


    internal class MaintenanceJob
    {
        public string JobId { get; }
        public string Title { get; }
        public string Description { get; }
        public string Location { get; }
        public string Priority { get; }
        public DateTime ReportedTime { get; }
        public string Status { get; set; } = "Pending";
        public DateTime? StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public TimeSpan AccumulatedTime { get; set; } = TimeSpan.Zero;
        public string Notes { get; set; } = "";
        public string PhotoPath { get; set; }

        public MaintenanceJob(string id, string title, string description,
            string location, string priority, DateTime reportedTime)
        {
            JobId = id;
            Title = title;
            Description = description;
            Location = location;
            Priority = priority;
            ReportedTime = reportedTime;
        }

    }
}
