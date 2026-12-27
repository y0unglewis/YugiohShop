using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace YugiohShop
{
    public static class CurrentUser
    {
        public static int UserId { get; set; }
        public static string Username { get; set; } = "";
        public static string Role { get; set; } = "";
        public static bool IsAdmin => string.Equals(Role, "admin", StringComparison.OrdinalIgnoreCase);

        public static void Clear()
        {
            UserId = 0;
            Username = "";
            Role = "";
        }
    }
}
