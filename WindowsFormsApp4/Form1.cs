using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp4
{
    public partial class Form1 : Form
    {
        public Action OnUpdate;
        public float tickPeriod = 0.5f;

        public int startPlayers = 40;
        public int playersPerPeriod = 10;

        public float minSkill = 0.1f;
        public float maxSkill = 6f;

        public int teamsCount = 4;
        public int playersPerTeam = 2;

        public int losseFactor = 3;
        public int winFactor = 10;

        public int maxRank = 30;

        public int rawHeight = 20;
        public int columnsWidth => (int)(this.ClientSize.Width / maxRank);

        public FlowLayoutPanel[] columns;

        public List<Player> players = new List<Player>();

        private CancellationTokenSource _cts = new CancellationTokenSource();
        public Form1()
        {
            InitializeComponent();
        }

        public async Task Start()
        {

            columns = new FlowLayoutPanel[maxRank];

            for (int i = 0; i < maxRank; i++)
            {
                FlowLayoutPanel panel = new FlowLayoutPanel();
                panel.FlowDirection = FlowDirection.TopDown;
                panel.WrapContents = false;
                panel.AutoScroll = true;
                panel.Width = columnsWidth;
                panel.Height = this.ClientSize.Height;
                panel.Location = new Point(i * panel.Width + panel.Width / 2, 10);
                this.Controls.Add(panel);
                columns[i] = panel;
            }

            players.AddRange(Generate(startPlayers, minSkill, maxSkill));

            OnUpdate += () =>
            {
                players.Sort();
                int totalPlayers = teamsCount * playersPerTeam;
                for (int i = 0; i < (int)(players.Count / totalPlayers); i++)
                {
                    Player[][] currentPlayers = new Player[teamsCount][];
                    float[] chances = Enumerable.Repeat(1f, teamsCount).ToArray();
                    for (int k = 0; k < teamsCount; k++)
                    {
                        currentPlayers[k] = new Player[playersPerTeam];
                        for (int j = 0; j < playersPerTeam; j++)
                        {
                            currentPlayers[k][j] = players[i * totalPlayers + k * playersPerTeam + j];
                            chances[k] *= currentPlayers[k][j].skill;

                        }
                    }
                    int winner = Roll(chances);
                    for (int k = 0; k < teamsCount; k++)
                    {
                        foreach (Player p in currentPlayers[k])
                        {
                            bool isWinner = k == winner;
                            p.matchHistory.Add(isWinner);
                            if (isWinner)
                            {
                                p.rank = Math.Min(maxRank - 1, p.rank + winFactor);
                            }
                            else
                            {
                                p.rank = Math.Max(0, p.rank - losseFactor);
                            }
                            columns[p.rank].Controls.Add(p.label);
                        }
                    }
                }

            };

            while (true)
            {
                await Task.Delay((int)(tickPeriod * 1000), _cts.Token);
                Invoke(OnUpdate);
            }
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            await Start();
        }

        public List<Player> Generate(int count, float minSkill, float maxSkill)
        {
            List<Player> result = new List<Player>();
            for (int i = 0; i < count; i++)
            {
                result.Add(new Player(minSkill, maxSkill, new Label()
                { 
                    Size = new Size(columnsWidth - 6, rawHeight),
                }));
                result[i].label.Text = result[i].skill.ToString();
                this.Controls.Add(result[i].label);
                columns[0].Controls.Add(result[i].label);
            }
            return result;
        }

        public int Roll(float[] chances)
        {
            float total = chances.Sum();
            float roll = (float)(new Random().NextDouble() * total);
            float accum = 0f;
            for (int i = 0; i < chances.Length; i++)
            {
                accum += chances[i];
                if (roll <= accum)
                {
                    return i;
                }
            }
            return -1;
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _cts.Cancel(); // аккуратно останавливаем поток
            base.OnFormClosing(e);
        }

    }

    public class Player : IComparable<Player>
    {
        public Label label;

        public float skill;
        public int rank = 0;

        public List<bool> matchHistory = new List<bool>();

        public Player(float minSkill, float maxSkill, Label label)
        {
            this.label = label;
            skill = (float)(new Random().NextDouble() * (maxSkill - minSkill) + minSkill);
            label.Text = skill.ToString();
        }

        public int CompareTo(Player other)
        {
            return this.rank.CompareTo(other.rank);
        }
    }
}
