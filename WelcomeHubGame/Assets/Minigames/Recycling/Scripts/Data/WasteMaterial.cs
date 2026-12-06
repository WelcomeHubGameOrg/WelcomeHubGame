namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>What an item is made of; decides the sound it makes when it lands in a target (§10).</summary>
    public enum WasteMaterial
    {
        /// <summary>Bottles, jars, drinking glass.</summary>
        Glass = 0,
        /// <summary>Cans, tins, foil.</summary>
        Metal = 1,
        /// <summary>Plastic packaging and bottles.</summary>
        Plastic = 2,
        /// <summary>Newspaper, flyers, receipts, paper towels.</summary>
        Paper = 3,
        /// <summary>Boxes, cartons, tubes.</summary>
        Cardboard = 4,
        /// <summary>Food waste.</summary>
        Organic = 5,
        /// <summary>Anything else.</summary>
        Mixed = 6
    }
}
