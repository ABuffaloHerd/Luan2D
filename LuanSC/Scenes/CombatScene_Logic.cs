using LuanSC.Data;
using LuanSC.Data.Components;
using LuanSC.Objects;
using LuanSC.Objects.Weapons;
using SadConsole.Entities;
using SadConsole;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using LuanSC.Data.Components.AI;
using System.Diagnostics;
using System.Security.AccessControl;
using LuanSC.Data.Levels;
using LuanSC.Data.Combat;

namespace LuanSC.Scenes
{
    public partial class CombatScene : ICombatContext
    {
        public IReadOnlyList<GameObject> Objects => gameObjects;
        private List<GameObject> gameObjects = new();

        private EntityManager entityManager = new();

        /// <summary>
        /// Queue of game object sorted by speed. Pop this nigga to get the next object's turn
        /// </summary>
        private Queue<GameObject> queue = new();
        private GameObject currentControlledGameObject = null;
        private Queue<TurnAction> aiPlan;   // null means "no plan yet for this turn"
        private TimeSpan aiTimer = TimeSpan.Zero;

        /// <summary>
        /// Builds fresh units from the settings and puts them in the arena.
        /// </summary>
        private void InitObjects(CombatSettings settings)
        {
            surface.SadComponents.Add(entityManager);

            foreach (var obj in settings.BuildObjects(this))
            {
                gameObjects.Add(obj);
                entityManager.Add(obj);
            }

            conditions = new CombatConditions(settings.Conditions, gameObjects);

            // build the turn queue
            BuildTurnQueue();
            AnnounceRound();

            // Kick off the first turn or we're in trouble
            StartNextTurn();
        }

        private void BuildTurnQueue()
        {
            // objects in gameObjects sorted by speed
            List<GameObject> ordered = gameObjects
                .Where(TakesTurns)
                .OrderByDescending(e => e.GetComponent<SpeedComponent>().Speed)
                .ToList();

            queue = new Queue<GameObject>(ordered);
        }

        /// <summary>
        /// Needs speed and something to drive it, an AI or the player. A target dummy has speed but no AI, so it never gets a turn.
        /// </summary>
        private static bool TakesTurns(GameObject obj)
            => obj.GetComponent<SpeedComponent>() is not null
            && (obj.GetComponent<AIComponent>() is not null || obj.GetComponent<ControllableComponent>() is not null);

        private void StartNextTurn()
        {
            if (fightResult is not null) return;

            // finish up the previous turn, unless they died during it
            if (currentControlledGameObject is not null && gameObjects.Contains(currentControlledGameObject))
            {
                currentControlledGameObject.GetComponent<EffectComponent>()?.TickEnd(this, msg => fightFeed.AddLine(msg));
                Cull();
                if (fightResult is not null) return;
            }

            // separate the previous turn's messages from the next one's
            if (currentControlledGameObject is not null)
                fightFeed.AddDivider();

            if (queue.Count <= 0)
            {
                BuildTurnQueue(); // the cycle begins anew

                if (queue.Count > 0)
                {
                    conditions.RoundsCompleted++;
                    CheckConditions();
                    if (fightResult is not null) return;

                    AnnounceRound();
                }
            }

            // nobody left who can take a turn
            if (queue.Count <= 0)
            {
                currentControlledGameObject = null;
                return;
            }

            // Dequeue and run
            currentControlledGameObject = queue.Dequeue();
            currentControlledGameObject.Blink();

            aiPlan = null;
            aiTimer = -GameObject.BlinkDuration; // let the blink finish before the AI's first action

            // effect processing
            var effects = currentControlledGameObject.GetComponent<EffectComponent>();
            effects?.Tick(this);

            // Poison can kill the actor before they get to move
            Cull();
            if (fightResult is not null) return;

            if (!gameObjects.Contains(currentControlledGameObject))
            {
                StartNextTurn();
                return;
            }

            RefreshTurnOrder();

            // fresh HUD for the new unit
            hud.Reset();

            // look at whoever's turn it is, even if the player was looking around
            cameraFollowing = true;

            // don't carry a half aimed spell into someone else's turn
            CancelTargeting();

            // reload action counters
            currentControlledGameObject.GetComponent<ActionComponent>()?.Refill();

            // resource regen and anything else that ticks on its owner's turn
            foreach (IOnTurnStartListener listener in currentControlledGameObject.Components.OfType<IOnTurnStartListener>().ToList())
            {
                listener.OnTurnStart(this);
            }

            // report to the fight feed
            fightFeed.AddLine($"{currentControlledGameObject.Name}'s turn.");

            // magic circles and the like
            NotifyOwnerTurnStart(currentControlledGameObject);
        }

        private void RefreshTurnOrder()
        {
            order.Clear();
            int y = 0;

            // print the current object's turn
            if (currentControlledGameObject is not null)
                order.Print(0, y++, ColoredString.Parser.Parse($"[c:r f:Black][c:r b:Yellow]{currentControlledGameObject.Name}"));

            foreach (var obj in queue)
            {
                order.Print(0, y++, ColoredString.Parser.Parse(obj.Name));
            }
        }

        /// <summary>
        /// remove the corpses of the dead instead of leaving them where they fall
        /// </summary>
        private void Cull()
        {
            // keep going until nobody's left, a death listener can kill more units on the way out
            List<GameObject> dead;
            while ((dead = FindDead()).Count > 0)
            {
                foreach (GameObject obj in dead)
                {
                    if (!gameObjects.Contains(obj)) continue; // already vanished with their owner

                    // a broken form throws its owner back out instead of killing them.
                    // The message is the same for every form for now, change it here.
                    if (obj.GetComponent<FormComponent>() is FormComponent form)
                    {
                        string formName = obj.Name;
                        form.Revert(this);

                        GameEvents.Publish(new CombatEvent.GenericMessage($"The {formName} is destroyed! {obj.Name} is thrown clear."));
                        RefreshTurnOrder();
                        continue;
                    }

                    GameEvents.Publish(new CombatEvent.EntityDied(obj, obj.GetComponent<HPComponent>().LastHit));

                    // before removing them, so their summons are still around to get hit
                    foreach (IDeathListener listener in obj.Components.OfType<IDeathListener>().ToList())
                    {
                        listener.OnDeath(this);
                    }

                    RemoveGameObject(obj);
                }
            }

            CheckConditions();
        }

        // a copy, RemoveGameObject changes gameObjects
        private List<GameObject> FindDead()
        {
            return gameObjects
                .Where(obj => obj.GetComponent<HPComponent>() is { IsAlive: false })
                .ToList();
        }

        private static ActionType? ActionTypeOf(TurnAction action)
        {
            return action switch
            {
                TurnAction.Move => ActionType.MOVE,
                TurnAction.Attack => ActionType.ATTACK,
                TurnAction.Summon summon => summon.Cost,
                TurnAction.Cast cast => cast.Spell.Type,
                TurnAction.UseItem => ActionType.ITEM, // whatever the item's own action is
                _ => null // if they ain't declared it's free dawg it's lit
            };
        }

        private void Execute(GameObject actor, TurnAction action)
        {
            // Check if the actor has enough action points to perform the action
            ActionType? type = ActionTypeOf(action);
            ActionComponent actions = actor.GetComponent<ActionComponent>();

            if (type is not null && actions is not null && !actions.CanSpend(type.Value))
            {
                // Not enough action points, cannot perform the action
                GameEvents.Publish(new CombatEvent.GenericMessage($"{actor.Name} has no {type.Value} actions left."));
                return;
            }

            // track if successful and only spend points if it was
            bool success = Perform(actor, action);

            // now spend the points
            if (success && type is not null)
            {
                actions?.TrySpend(type.Value);
            }

            // EndTurn already culled inside StartNextTurn
            if (action is TurnAction.EndTurn) return;

            // after anything that worked, not only Move, so teleporting onto an item counts too
            if (success && gameObjects.Contains(actor))
                PickUp(actor);

            Cull();

            // the actor died on their own turn, move on
            if (!gameObjects.Contains(actor))
                StartNextTurn();
        }

        /// <summary>
        /// Does the action, without the action counters. UseItem comes back through here for the item's own action.
        /// </summary>
        /// <returns>false if nothing happened, so Execute doesn't spend the action.</returns>
        private bool Perform(GameObject actor, TurnAction action)
        {
            switch (action)
            {
                case TurnAction.Move move:
                    Point target = actor.Position + move.Direction.ToVector();
                    if (!IsWalkable(target)) return false;

                    actor.Position = target;
                    return true;

                case TurnAction.Face face:
                    actor.Direction = face.Direction;
                    return false; // free

                case TurnAction.Attack:
                    return Attack(actor);

                case TurnAction.Summon summon:
                    return Summon(actor, summon);

                case TurnAction.Cast cast:
                    return ResolveCast(actor, cast);

                case TurnAction.UseItem use:
                    return UseItem(actor, use);

                case TurnAction.EndTurn:
                    // Notify the fight feed that the turn has ended
                    fightFeed.AddLine($"{actor.Name} ends their turn.");
                    StartNextTurn();
                    return false;
            }

            return false;
        }

        private void UpdateAI(TimeSpan delta)
        {
#if DEBUG
            Debug.Print($"UpdateAI: {currentControlledGameObject.Name} ({currentControlledGameObject.Position})");
#endif
            AIComponent ai = currentControlledGameObject.GetComponent<AIComponent>();
            if (ai is null) return;

            // hold Tab to fast forward. Scaling the time shortens the wait for the blink and the wait between actions
            if (GameHost.Instance.Keyboard.IsKeyDown(SadConsole.Input.Keys.Tab))
                delta *= GameSettings.FAST_FORWARD_SPEED;

            aiTimer += delta;
            if (aiTimer < ai.ActionDelay) return;
            aiTimer = TimeSpan.Zero;

            // Plan late, after the effects tick. Poison can kill the actor first.
            if (aiPlan is null)
            {
                aiPlan = new Queue<TurnAction>(ai.Behavior.PlanTurn(currentControlledGameObject, this));
                aiPlan.Enqueue(new TurnAction.EndTurn()); // the plan always ends the turn
            }

            // Face and EndTurn show nothing, so they don't get a delay of their own.
            // Face runs with the action after it, EndTurn runs with the action before it.
            GameObject actor = currentControlledGameObject;
            while (true)
            {
                TurnAction action = aiPlan.Dequeue();
                Execute(actor, action);

                // the turn ended or the actor died, the plan is gone
                if (fightResult is not null || currentControlledGameObject != actor || aiPlan is null || aiPlan.Count == 0) break;

                if (action is not TurnAction.Face && aiPlan.Peek() is not TurnAction.EndTurn) break;
            }
        }

        public bool IsWalkable(Point targetPos)
        {
            // checks if the target position is out of bounds or on top of another entity
            foreach (var obj in gameObjects)
            {
                // if it has collision
                if (obj.Position == targetPos)
                {
                    if (obj.GetComponent<CollisionComponent>() != null)
                    {
                        return false;
                    }
                }
            }

            if (targetPos.X < 0 || targetPos.Y < 0) return false;
            if (targetPos.X >= surface.Width || targetPos.Y >= surface.Height) return false;

            return true;
        }
    }
}
