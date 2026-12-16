using System;
using System.Collections.Generic;
using System.Text;
using LuanSC.Data.Combat;
using LuanSC.Data.Components.AI;

namespace LuanSC.Data.Components
{
    /// <summary>
    /// Listens for events when damage is dealt.
    /// </summary>
    public interface IDamageDealtListener
    {
        void OnDamageDealt(DamageRecord damage, ICombatContext context);
    }
}
