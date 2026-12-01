namespace BridgeBidding
{

    public class LCStandard : Bidder, IBiddingSystem
    {

        public PositionCalls GetPositionCalls(PositionState ps)
        {
            PositionCalls calls;
            if (ps.Role == PositionRole.Opener && ps.RoleRound == 1)
            {
                calls = Open.GetPositionCalls(ps);
            }
            else if (ps.Role == PositionRole.Overcaller && ps.RoleRound == 1)
            {
                calls = Overcall.GetPositionCalls(ps);
            }
            else
            {
                calls = new PositionCalls(ps);
                calls.AddRules(Compete.CompBids);
            }

            // Cappelletti honesty.  A partnership that configured the convention gets a natural
            // call here whenever the auction is Cappelletti-shaped but outside its trigger scope
            // - a passed hand in the balancing seat, or a 1NT the opponents have redoubled - and
            // those positions never reach Cappelletti.InitiateConvention at all.  Without this
            // stamp the engine would hand back a natural-looking overcall to a pair that had just
            // been told the convention was in force.  It is a no-op in every other position,
            // including every position where the convention did fire.
            Cappelletti.MarkOutsideTriggerScope(calls, ps);
            return calls;
        }


		public static (int, int) PairGameInvite = (23, 24);
		public static (int, int) PairGame = (25, 31);


        // TODO: This is not a great name.  Not exactly right.  Fix later.....
        public static (int, int) LessThanOvercall = (0, 17);
        public static (int, int) Overcall1Level = (7, 17);
        public static (int, int) OvercallStrong2Level = (13, 17);
        public static (int, int) OvercallWeak2Level = (7, 11);
        public static (int, int) OvercallWeak3Level = (7, 11);




    }
}
