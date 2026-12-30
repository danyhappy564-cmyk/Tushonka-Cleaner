using Comfort.Common;
using EFT;

namespace Tushonka.Cleaner.Client
{
    public static class GameHelper
    {
        public static bool IsInGame()
        {
            GameWorld gameWorld = Singleton<GameWorld>.Instance;

            if (gameWorld == null || gameWorld.MainPlayer == null)
            {
                return false;
            }

            // A trader's room is a game world with a player but no map name; only a named map is a raid.
            string location = gameWorld.MainPlayer.Location;
            return !string.IsNullOrEmpty(location) && location != "hideout";
        }
    }
}