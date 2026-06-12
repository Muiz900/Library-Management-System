using Server.Models;

namespace Client.WPF
{
    public interface IAppSession
    {
        string Token { get; set; }
        string Role { get; set; }
        string UserName { get; set; }
        User CurrentUser { get; set; }
        bool IsAuthenticated { get; }
        void Clear();
    }

    public sealed class AppSession : IAppSession
    {
        public string Token { get; set; }
        public string Role { get; set; }
        public string UserName { get; set; }
        public User CurrentUser { get; set; }

        public bool IsAuthenticated => !string.IsNullOrWhiteSpace(Token);

        public void Clear()
        {
            Token = null;
            Role = null;
            UserName = null;
            CurrentUser = null;
        }
    }
}
