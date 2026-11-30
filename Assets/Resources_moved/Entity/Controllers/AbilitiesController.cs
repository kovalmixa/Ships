using Assets.Common.Interfaces;
using Assets.Entity.Interfaces;
using Assets.Entity.StatMods;
using Assets.Resources_moved.Common.ContainerComponents;
using Assets.Scripts.Actions;
using GameplayActions;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Assets.Entity.Controllers
{
    public class AbilitiesController : ICrud, IChanged
    {
        public AbilityUnit[] abilities = Array.Empty<AbilityUnit>();
        private readonly List<AbilityUnit> _runtimeAbilities = new();
        private readonly List<AbilityUnit> _addedAbilities = new();
        private readonly List<AbilityUnit> _setupAbilities = new();

        protected readonly Dictionary<AbilityUnit, float> abilityCooldowns = new();
        protected readonly TotalAbbilitiesController totalAbbilitiesCtr;
        protected readonly ActionDataController actionDataController;
        protected readonly IAbility source;

        public AbilitiesController(IEnumerable<AbilityUnit> setupAbilities, TotalAbbilitiesController totalAbbilities,
            ActionDataController actionDataController, IAbility source)
        {
            _setupAbilities = (List<AbilityUnit>)setupAbilities;
            totalAbbilitiesCtr = totalAbbilities;
            this.actionDataController = actionDataController;
            this.source = source;
            _isChanged = true;
        }

        public void Rebuild()
        {
            _runtimeAbilities.Clear();
            _runtimeAbilities.AddRange(_setupAbilities ?? Enumerable.Empty<AbilityUnit>());
            _runtimeAbilities.AddRange(_addedAbilities);
            _isChanged = false;
        }

        public IReadOnlyList<AbilityUnit> RuntimeAbilities
        {
            get
            {
                if (_isChanged) Rebuild();
                return _runtimeAbilities;
            }
        }


        public virtual void AddAbility(AbilityUnit ability)
        {
            _addedAbilities.Add(ability);
            _isChanged = true;
            totalAbbilitiesCtr.MarkChanged();
            ((List<AbilityUnit>)RuntimeAbilities).Add(ability);
        }

        public virtual bool RemoveAbility(AbilityUnit ability)
        {
            bool removedFromAdded = _addedAbilities.Remove(ability);
            bool removedFromRuntime = ((List<AbilityUnit>)RuntimeAbilities).Remove(ability);

            if (removedFromAdded || removedFromRuntime)
            {
                _isChanged = true;
                totalAbbilitiesCtr.MarkChanged();
                return true;
            }
            return false;
        }

        public virtual void RemoveAbilities()
        {
            _runtimeAbilities.Clear();
            _isChanged = true;
            totalAbbilitiesCtr.MarkChanged();
        }

        protected virtual (GameplayAction action, InteractionContext context, ActionData data)
            SetupActivationData(AbilityUnit abilityUnit)
        {
            var gameobject = source.GameObject;
            var startTransform = abilityUnit.abilityPosition;
            var context = new InteractionContext(
                abilityUnit.type,
                source.GetSnapshot(),
                gameobject,
                actionDataController,
                startTransform
            );
            var action = ActionProvider.GetActionByAbility(abilityUnit.type);
            var data = actionDataController.GetActionData(abilityUnit.type, context);
            return (action, context, data);
        }

        public virtual bool TryActivate(Vector2 targetPos, AbilityUnit abilityUnit)
        {
            var (action, context, data) = SetupActivationData(abilityUnit);
            if (action == null || !CanActivate(targetPos, abilityUnit) || data == null) return false;
            action.Execute(context, data, targetPos);
            //EventBrocker.Raise(new EntityInteractionEvent(context));
            return true;
        }

        public virtual bool CanActivate(Vector2 targetPos, AbilityUnit abilityUnit)
        {
            float time = Time.time;
            float activationRate = (source as IStats)?.GetLifetimeStatValue(StatType.ActivationRate) ?? 1f;
            float delay = abilityUnit.delay / activationRate;
            if (delay <= 0 || abilityUnit.isPassive) return true;
            abilityCooldowns.TryGetValue(abilityUnit, out float lastActivationTime);
            if (time - lastActivationTime < delay) return false;
            abilityCooldowns[abilityUnit] = time;
            return true;
        }

        #region IChanged

        private bool _isChanged = false;

        public bool IsChanged => _isChanged;

        public void MarkChanged() => _isChanged = true;

        #endregion

        #region ICrud

        public event Action OnChange;
        public event Action OnDelete;
        public event Action OnInsert;

        #endregion
    }
}