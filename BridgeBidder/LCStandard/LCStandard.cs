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
            else if (ps.Role == PositionRole.Overcaller &&
                     (ps.RoleRound == 1 || Cappelletti.AppliesAt(ps)))
            {
                // The second half of the condition is the passed-hand trigger: with the
                // CappellettiAfterPass agreement ON, a seat that opened with Pass is in the
                // trigger position and belongs on this ladder, where InitiateConvention redefines
                // Double and the 2-level calls.  With it OFF, AppliesAt is false and the seat falls
                // through to the competitive ladder below, which is the agreed natural answer.
                calls = Overcall.GetPositionCalls(ps);
            }
            else
            {
                var fundamentals = Cappelletti.FundamentalsCalls(ps);
                if (fundamentals != null) return fundamentals;
                calls = new PositionCalls(ps);
                calls.AddRules(Compete.CompBids);
            }

            // Cappelletti honesty.  A seat whose answer does NOT come from the convention - today
            // that is only the passed hand whose CappellettiAfterPass agreement is off - is told
            // which agreement governs the call it was handed.  It is a no-op everywhere else,
            // including every position the convention does bid, so it is safe to call here
            // unconditionally.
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
