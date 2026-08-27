namespace Riftborn.Core.Combat
{
    public enum Team
    {
        Player = 0,
        Enemy = 1
    }

    public static class TeamExtensions
    {
        public static Team Opposite(this Team team)
        {
            return team == Team.Player ? Team.Enemy : Team.Player;
        }
    }
}
