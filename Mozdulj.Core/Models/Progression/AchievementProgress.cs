namespace Mozdulj.Core;

public sealed record AchievementProgress(Achievement Badge,string Group,int Current,int Target,bool Earned);
