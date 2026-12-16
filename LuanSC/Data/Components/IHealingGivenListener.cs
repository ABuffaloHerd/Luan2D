using System;
using System.Collections.Generic;
using System.Text;
using LuanSC.Data.Combat;
using LuanSC.Data.Components.AI;

namespace LuanSC.Data.Components;

public interface IHealingGivenListener
{
    void OnHealingGiven(HealingRecord healing, ICombatContext context);
}
