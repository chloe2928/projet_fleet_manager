using System;

namespace projet_fleet_manager
{
    public static class Session
    {
        // URL du backend Laravel (à adapter si tu héberges autrement)
        public static string BaseUrl = "http://localhost:8000";

        public static string Token { get; set; } = "";
        public static int UserId { get; set; } = 0;
        public static string Role { get; set; } = "";
        public static string UserName { get; set; } = "";
    }
}

