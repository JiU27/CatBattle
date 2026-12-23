namespace Polybius.Combat
{
    public enum CardTargetType
    {
        None,
        SingleEnemy,
        AllEnemies,
        RandomEnemy
    }

    public enum CardType
    {
        Attack,
        Skill,
        Power,
        Status,
        Curse
    }

    public enum EffectTrigger
    {
        OnPlay,
        OnDraw,
        OnDiscard
    }

    public enum DrawPileInsertion
    {
        Top,
        Bottom,
        Random
    }

    public enum CardPlayBlockReason
    {
        None,
        Invalid,
        Unplayable,
        NotPlayerTurn,
        NeedTarget,
        NotEnoughEnergy
    }

    [System.Serializable]
    public class ValueOverride
    {
        public string key;
        public int value;
    }
}
