using System;
using System.Collections;
using System.Drawing;
using System.Windows.Forms;

namespace Discofi
{
    public sealed class MainForm : Form
    {
        private DiscordApi api;

        private Panel loginPanel;
        private TextBox proxyText;
        private TextBox emailText;
        private TextBox passwordText;
        private TextBox tokenText;
        private Label statusLabel;
        private Label appStatusLabel;

        private Panel appPanel;
        private ComboBox guildList;
        private ListBox channelList;
        private ListBox messageList;
        private TextBox messageText;
        private ArrayList guilds = new ArrayList();
        private ArrayList channels = new ArrayList();
        private ArrayList messages = new ArrayList();
        private Channel selectedChannel;
        private MenuItem editMenu;
        private MenuItem deleteMenu;

        public MainForm()
        {
            Text = "Discofi";
            Width = 240;
            Height = 320;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;

            api = new DiscordApi(Storage.LoadProxy());
            BuildLogin();
            BuildApp();
            ShowLogin();
        }

        private void BuildLogin()
        {
            loginPanel = new Panel();
            loginPanel.Dock = DockStyle.Fill;

            int y = 4;
            loginPanel.Controls.Add(MakeLabel("Proxy base", 4, y));
            proxyText = MakeTextBox(4, y + 14, Storage.LoadProxy(), 220);
            loginPanel.Controls.Add(proxyText);
            y += 42;

            loginPanel.Controls.Add(MakeLabel("Email", 4, y));
            emailText = MakeTextBox(4, y + 14, "", 220);
            loginPanel.Controls.Add(emailText);
            y += 42;

            loginPanel.Controls.Add(MakeLabel("Password", 4, y));
            passwordText = MakeTextBox(4, y + 14, "", 220);
            passwordText.PasswordChar = '*';
            loginPanel.Controls.Add(passwordText);
            y += 42;

            loginPanel.Controls.Add(MakeLabel("Token", 4, y));
            tokenText = MakeTextBox(4, y + 14, Storage.LoadToken(), 220);
            tokenText.PasswordChar = '*';
            loginPanel.Controls.Add(tokenText);
            y += 42;

            Button passwordButton = new Button();
            passwordButton.Text = "Password login";
            passwordButton.Bounds = new Rectangle(4, y, 112, 28);
            passwordButton.Click += new EventHandler(PasswordLogin);
            loginPanel.Controls.Add(passwordButton);

            Button tokenButton = new Button();
            tokenButton.Text = "Token login";
            tokenButton.Bounds = new Rectangle(120, y, 112, 28);
            tokenButton.Click += new EventHandler(TokenLogin);
            loginPanel.Controls.Add(tokenButton);
            y += 34;

            statusLabel = MakeLabel("Configure tlsp, then log in.", 4, y);
            statusLabel.Width = 230;
            loginPanel.Controls.Add(statusLabel);

            Controls.Add(loginPanel);
        }

        private void BuildApp()
        {
            appPanel = new Panel();
            appPanel.Dock = DockStyle.Fill;

            guildList = new ComboBox();
            guildList.Bounds = new Rectangle(4, 4, 232, 24);
            guildList.SelectedIndexChanged += new EventHandler(GuildChanged);
            appPanel.Controls.Add(guildList);

            channelList = new ListBox();
            channelList.Bounds = new Rectangle(4, 32, 232, 70);
            channelList.SelectedIndexChanged += new EventHandler(ChannelChanged);
            appPanel.Controls.Add(channelList);

            messageList = new ListBox();
            messageList.Bounds = new Rectangle(4, 106, 232, 112);
            appPanel.Controls.Add(messageList);

            messageText = MakeTextBox(4, 222, "", 232);
            appPanel.Controls.Add(messageText);

            Button refreshButton = new Button();
            refreshButton.Text = "Refresh";
            refreshButton.Bounds = new Rectangle(4, 252, 72, 26);
            refreshButton.Click += new EventHandler(RefreshClicked);
            appPanel.Controls.Add(refreshButton);

            Button sendButton = new Button();
            sendButton.Text = "Send";
            sendButton.Bounds = new Rectangle(80, 252, 72, 26);
            sendButton.Click += new EventHandler(SendClicked);
            appPanel.Controls.Add(sendButton);

            Button editButton = new Button();
            editButton.Text = "Edit";
            editButton.Bounds = new Rectangle(156, 252, 80, 26);
            editButton.Click += new EventHandler(EditClicked);
            appPanel.Controls.Add(editButton);

            appStatusLabel = MakeLabel("Ready", 4, 282);
            appStatusLabel.Width = 232;
            appPanel.Controls.Add(appStatusLabel);

            MainMenu menu = new MainMenu();
            MenuItem accountMenu = menu.MenuItems.Add("Account");
            accountMenu.MenuItems.Add("Refresh", new EventHandler(RefreshClicked));
            editMenu = accountMenu.MenuItems.Add("Edit selected", new EventHandler(EditClicked));
            deleteMenu = accountMenu.MenuItems.Add("Delete selected", new EventHandler(DeleteClicked));
            accountMenu.MenuItems.Add("Log out", new EventHandler(LogOut));
            Menu = menu;
            Controls.Add(appPanel);
        }

        private Label MakeLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.Bounds = new Rectangle(x, y, 230, 14);
            return label;
        }

        private TextBox MakeTextBox(int x, int y, string text, int width)
        {
            TextBox box = new TextBox();
            box.Text = text;
            box.Bounds = new Rectangle(x, y, width, 24);
            return box;
        }

        private void ShowLogin()
        {
            loginPanel.Visible = true;
            appPanel.Visible = false;
        }

        private void ShowApp()
        {
            loginPanel.Visible = false;
            appPanel.Visible = true;
            Text = "Discofi";
        }

        private void SetStatus(string text)
        {
            statusLabel.Text = text;
        }

        private void PasswordLogin(object sender, EventArgs e)
        {
            try
            {
                if (emailText.Text.Trim().Length == 0 || passwordText.Text.Length == 0)
                    throw new DiscordException("Enter email and password.");
                SetStatus("Logging in...");
                api = new DiscordApi(proxyText.Text.Trim());
                api.Token = api.Login(emailText.Text.Trim(), passwordText.Text);
                Storage.SaveProxy(proxyText.Text.Trim());
                Storage.SaveToken(api.Token);
                OpenApp();
            }
            catch (Exception ex) { SetStatus(ex.Message); }
        }

        private void TokenLogin(object sender, EventArgs e)
        {
            try
            {
                if (tokenText.Text.Trim().Length == 0)
                    throw new DiscordException("Enter a Discord token.");
                SetStatus("Verifying token...");
                api = new DiscordApi(proxyText.Text.Trim());
                api.Token = tokenText.Text.Trim();
                api.Get("/users/@me");
                Storage.SaveProxy(proxyText.Text.Trim());
                Storage.SaveToken(api.Token);
                OpenApp();
            }
            catch (Exception ex) { SetStatus(ex.Message); }
        }

        private void OpenApp()
        {
            ShowApp();
            LoadGuilds();
        }

        private void LogOut(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("Remove the saved token?", "Discofi",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (result != DialogResult.Yes) return;
            Storage.SaveToken("");
            tokenText.Text = "";
            api.Token = "";
            ShowLogin();
        }

        private void LoadGuilds()
        {
            try
            {
                appStatusLabel.Text = "Loading...";
                guilds.Clear();
                guildList.Items.Clear();

                Guild direct = new Guild();
                direct.Id = "@me";
                direct.Name = "Direct Messages";
                guilds.Add(direct);
                guildList.Items.Add(direct);

                JsonArray guildArray = api.Get("/users/@me/guilds") as JsonArray;
                if (guildArray != null)
                {
                    for (int i = 0; i < guildArray.Count; i++)
                    {
                        JsonObject value = guildArray.GetObject(i);
                        Guild guild = new Guild();
                        guild.Id = value.GetString("id");
                        guild.Name = value.GetString("name");
                        if (guild.Name == null) guild.Name = "Server";
                        guilds.Add(guild);
                        guildList.Items.Add(guild);
                    }
                }
                guildList.SelectedIndex = 0;
                appStatusLabel.Text = "Ready";
            }
            catch (Exception ex) { appStatusLabel.Text = ex.Message; }
        }

        private void GuildChanged(object sender, EventArgs e)
        {
            if (guildList.SelectedIndex < 0) return;
            Guild guild = guildList.Items[guildList.SelectedIndex] as Guild;
            if (guild == null) return;
            LoadChannels(guild);
        }

        private void LoadChannels(Guild guild)
        {
            try
            {
                channels.Clear();
                channelList.Items.Clear();
                messageList.Items.Clear();
                messages.Clear();

                JsonArray channelArray;
                if (guild.Id == "@me")
                    channelArray = api.Get("/users/@me/channels") as JsonArray;
                else
                    channelArray = api.Get("/guilds/" + guild.Id + "/channels") as JsonArray;

                if (channelArray != null)
                {
                    for (int i = 0; i < channelArray.Count; i++)
                    {
                        JsonObject value = channelArray.GetObject(i);
                        Channel channel = new Channel();
                        channel.Id = value.GetString("id");
                        channel.Type = value.GetString("type");
                        channel.Name = value.GetString("name");

                        if ((channel.Name == null || channel.Name.Length == 0) && value.Has("recipients"))
                        {
                            JsonArray recipients = value.GetArray("recipients");
                            if (recipients != null && recipients.Count > 0)
                            {
                                JsonObject recipient = recipients.GetObject(0);
                                channel.Name = recipient.GetString("username");
                                if (recipient.GetString("global_name") != null)
                                    channel.Name = recipient.GetString("global_name");
                            }
                        }
                        if (channel.Name == null) channel.Name = "Channel";

                        string type = channel.Type;
                        if (type != "2" && type != "4")
                        {
                            channels.Add(channel);
                            channelList.Items.Add(channel);
                        }
                    }
                }
                if (channelList.Items.Count > 0) channelList.SelectedIndex = 0;
            }
            catch (Exception ex) { appStatusLabel.Text = ex.Message; }
        }

        private void ChannelChanged(object sender, EventArgs e)
        {
            if (channelList.SelectedIndex < 0) return;
            selectedChannel = channelList.Items[channelList.SelectedIndex] as Channel;
            if (selectedChannel != null) LoadMessages();
        }

        private void LoadMessages()
        {
            try
            {
                messageList.Items.Clear();
                messages.Clear();
                JsonArray array = api.Get("/channels/" + selectedChannel.Id + "/messages?limit=25") as JsonArray;
                if (array != null)
                {
                    for (int i = array.Count - 1; i >= 0; i--)
                    {
                        JsonObject value = array.GetObject(i);
                        Message message = new Message();
                        message.Id = value.GetString("id");
                        message.Content = value.GetString("content");
                        if (message.Content == null) message.Content = "";

                        JsonObject author = value.GetObject("author");
                        if (author != null)
                        {
                            message.Author = author.GetString("global_name");
                            if (message.Author == null) message.Author = author.GetString("username");
                        }
                        messages.Add(message);
                        messageList.Items.Add(message);
                    }
                }
            }
            catch (Exception ex) { appStatusLabel.Text = ex.Message; }
        }

        private void RefreshClicked(object sender, EventArgs e)
        {
            if (selectedChannel == null) LoadGuilds();
            else LoadMessages();
        }

        private void SendClicked(object sender, EventArgs e)
        {
            if (selectedChannel == null)
            {
                appStatusLabel.Text = "Select a channel.";
                return;
            }
            try
            {
                string content = messageText.Text;
                if (content.Trim().Length == 0) return;
                Hashtable body = new Hashtable();
                body["content"] = content;
                api.Post("/channels/" + selectedChannel.Id + "/messages", body);
                messageText.Text = "";
                LoadMessages();
            }
            catch (Exception ex) { appStatusLabel.Text = ex.Message; }
        }

        private void EditClicked(object sender, EventArgs e)
        {
            if (messageList.SelectedIndex < 0 || selectedChannel == null)
            {
                appStatusLabel.Text = "Select a message.";
                return;
            }
            if (messageText.Text.Trim().Length == 0)
            {
                appStatusLabel.Text = "Put the new text in the message box.";
                return;
            }
            try
            {
                Message message = messages[messageList.SelectedIndex] as Message;
                if (message == null) return;
                Hashtable body = new Hashtable();
                body["content"] = messageText.Text;
                api.Patch("/channels/" + selectedChannel.Id + "/messages/" + message.Id, body);
                messageText.Text = "";
                LoadMessages();
            }
            catch (Exception ex) { appStatusLabel.Text = ex.Message; }
        }

        private void DeleteClicked(object sender, EventArgs e)
        {
            if (messageList.SelectedIndex < 0 || selectedChannel == null)
            {
                appStatusLabel.Text = "Select a message.";
                return;
            }
            DialogResult result = MessageBox.Show("Delete this message?", "Discofi",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (result != DialogResult.Yes) return;
            try
            {
                Message message = messages[messageList.SelectedIndex] as Message;
                api.Delete("/channels/" + selectedChannel.Id + "/messages/" + message.Id);
                LoadMessages();
            }
            catch (Exception ex) { appStatusLabel.Text = ex.Message; }
        }
    }
}
