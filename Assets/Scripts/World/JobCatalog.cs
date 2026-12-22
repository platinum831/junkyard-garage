using UnityEngine;

namespace JunkyardGarage
{
    public sealed class JobTemplate
    {
        public string customer;
        public string customerPlace;
        public string title;
        public string cargo;
        public string pickupName;
        public string dropoffName;
        public Vector3 pickup;
        public Vector3 dropoff;
        public int pay;
        public float timeLimit;
    }

    /// <summary>Fixed customers, routes, and pay for the job board.</summary>
    public static class JobCatalog
    {
        public const int OfferCount = 3;

        public static readonly JobTemplate[] Templates =
        {
            new JobTemplate
            {
                customer = "Nora", customerPlace = "Diner", title = "Hot pie run", cargo = "hot pies",
                pickupName = "Diner Plaza", dropoffName = "Library Steps",
                pickup = new Vector3(38.2f, 0f, -16f), dropoff = new Vector3(20f, 0f, 39.0f),
                pay = 120, timeLimit = 90f
            },
            new JobTemplate
            {
                customer = "Old Pete", customerPlace = "Scrap yard", title = "Scrap pickup", cargo = "crate of scrap",
                pickupName = "Warehouse Dock", dropoffName = "Motel Lot",
                pickup = new Vector3(-38.2f, 0f, 23f), dropoff = new Vector3(-38.2f, 0f, -18f),
                pay = 140, timeLimit = 105f
            },
            new JobTemplate
            {
                customer = "Mara", customerPlace = "Motel", title = "Guest's trunk", cargo = "guest's trunk",
                pickupName = "Motel Lot", dropoffName = "Hardware Lot",
                pickup = new Vector3(-38.2f, 0f, -18f), dropoff = new Vector3(38.2f, 0f, 21f),
                pay = 135, timeLimit = 110f
            },
            new JobTemplate
            {
                customer = "Toby", customerPlace = "Hardware", title = "Tool delivery", cargo = "box of tools",
                pickupName = "Hardware Lot", dropoffName = "Diner Plaza",
                pickup = new Vector3(38.2f, 0f, 21f), dropoff = new Vector3(38.2f, 0f, -16f),
                pay = 125, timeLimit = 95f
            },
            new JobTemplate
            {
                customer = "June", customerPlace = "Library", title = "Book return", cargo = "box of books",
                pickupName = "Library Steps", dropoffName = "Auto Parts Lot",
                pickup = new Vector3(20f, 0f, 39.0f), dropoff = new Vector3(36.2f, 0f, -52f),
                pay = 150, timeLimit = 115f
            },
            new JobTemplate
            {
                customer = "Ray", customerPlace = "Auto Parts", title = "Parts run", cargo = "rebuilt alternator",
                pickupName = "Auto Parts Lot", dropoffName = "Warehouse Dock",
                pickup = new Vector3(36.2f, 0f, -52f), dropoff = new Vector3(-38.2f, 0f, 23f),
                pay = 160, timeLimit = 120f
            },
            new JobTemplate{customer="Jo",customerPlace="Marina",title="Across Mill River",cargo="propeller",pickupName="Auto Parts Lot",dropoffName="Marina",pickup=new Vector3(36,0,-52),dropoff=new Vector3(171,0,53),pay=390,timeLimit=205},
            new JobTemplate{customer="Eli",customerPlace="Freight",title="County freight",cargo="mill parts",pickupName="Sawmill",dropoffName="Freight Depot",pickup=new Vector3(230,0,-99),dropoff=new Vector3(-187,0,89),pay=690,timeLimit=310},
            new JobTemplate{customer="May",customerPlace="River Inn",title="Slalom supplies",cargo="cones",pickupName="Race Shop",dropoffName="River Inn",pickup=new Vector3(-134,0,-107),dropoff=new Vector3(77,0,135),pay=470,timeLimit=250}
        };

        /// <summary>Offers are deterministic, so the same save always shows the same three jobs.</summary>
        public static int OfferIndex(int jobsDone, int slot)
        {
            int count = Templates.Length;
            if (count <= 0)
            {
                return 0;
            }
            int value = jobsDone * OfferCount + slot;
            return ((value % count) + count) % count;
        }

        public static JobTemplate Get(int index)
        {
            return Templates[Mathf.Clamp(index, 0, Templates.Length - 1)];
        }
    }
}

