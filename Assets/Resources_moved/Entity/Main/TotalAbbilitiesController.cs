using Assets.Global;
using Assets.Global.Enums;
using Entity.Controllers;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets.Entity.Controllers
{
    public class TotalAbbilitiesController
    {
        private EntityController _entityController;

        private readonly Dictionary<AbilityType, Action<Vector3>> _activeAbilities = new();
        private readonly Dictionary<WeaponType, Action<Vector3>> _weaponAbilities = new();
        private readonly Dictionary<AbilityType, Action<Vector3>> _entityAbilities = new();

        private bool _Changed = true;

        public TotalAbbilitiesController(EntityController entityController) => _entityController = entityController;

        public void MarkChanged() => _Changed = true;

        private void RebuildIfNeeded()
        {
            if (!_Changed) return;

            _activeAbilities.Clear();
            _weaponAbilities.Clear();

            var hull = _entityController != null ? _entityController.Hull : null;
            if (hull != null && hull.equipments != null)
            {
                void RegisterAbility<TKey>(
                    Dictionary<TKey, Action<Vector3>> dictionary,
                    TKey key,
                    Action<Vector3> action)
                {
                    if (!dictionary.ContainsKey(key)) dictionary[key] = null;
                    dictionary[key] += action;
                }

                var equipments = hull.equipments.ToList();

                // 1. Hull abilities
                if (hull.RuntimeAbilities != null)
                {
                    foreach (var ability in hull.RuntimeAbilities.ToList())
                    {
                        RegisterAbility(_activeAbilities, ability.type,
                            (targetPos) => hull.Activate(targetPos, ability));
                    }
                }

                // 2. Group weapon abilities
                var weaponGroups = EquipmentHandler.GroupWeaponsByTier(equipments);
                foreach (var kvp in weaponGroups)
                {
                    WeaponType weaponType = kvp.Key;
                    foreach (var equipment in kvp.Value)
                    {
                        if (equipment?.RuntimeAbilities == null) continue;

                        var groupAbilities = equipment.RuntimeAbilities
                            .Where(a => a.mode == AbilityActivationMode.WeaponGroup)
                            .ToList();

                        foreach (var ability in groupAbilities)
                        {
                            var currentEquipment = equipment;
                            var currentAbility = ability;

                            RegisterAbility(_weaponAbilities, weaponType,
                                (targetPos) => currentEquipment.Activate(targetPos, currentAbility));
                        }
                    }
                }

                // 3. Active equipment abilities
                foreach (var equipment in equipments)
                {
                    if (equipment?.RuntimeAbilities == null) continue;

                    var activeAbilities = equipment.RuntimeAbilities
                        .Where(a => a.mode == AbilityActivationMode.ActiveAbility)
                        .ToList();

                    foreach (var ability in activeAbilities)
                    {
                        var currentEquipment = equipment;
                        var currentAbility = ability;
                        RegisterAbility(_activeAbilities, ability.type,
                            (targetPos) => currentEquipment.Activate(targetPos, currentAbility));
                    }
                }
            }
            _Changed = false;
        }

        public void Invoke(Vector3 targetPos, WeaponType weaponType)
        {
            if (weaponType == WeaponType.None) return;
            if (IsPositionBlocked(targetPos)) return;

            RebuildIfNeeded();

            if (_weaponAbilities.TryGetValue(weaponType, out var weaponAction)) weaponAction?.Invoke(targetPos);
        }

        public void Invoke(Vector3 targetPos, AbilityType abilityType)
        {
            if (abilityType == AbilityType.None) return;
            if (IsAttackAbility(abilityType) && IsPositionBlocked(targetPos)) return;

            RebuildIfNeeded();
            if (_activeAbilities.TryGetValue(abilityType, out var equipAction)) equipAction?.Invoke(targetPos);
            if (_entityAbilities.TryGetValue(abilityType, out var entityAction)) entityAction?.Invoke(targetPos);
        }

        public void RegisterEntityAbility(AbilityType key, Action<Vector3> action)
        {
            if (key == AbilityType.None || action == null) return;
            if (!_entityAbilities.ContainsKey(key)) _entityAbilities[key] = null;
            _entityAbilities[key] += action;
        }

        public void UnregisterEntityAbility(AbilityType key, Action<Vector3> action)
            { if (_entityAbilities.ContainsKey(key)) _entityAbilities[key] -= action; }

        private static bool IsAttackAbility(AbilityType type) => type switch
        {
            AbilityType.FireWeapon => true,
            AbilityType.LaunchAircraft => true,
            AbilityType.LaunchMissile => true,
            AbilityType.LaunchTorpedo => true,
            AbilityType.DropBomb => true,
            AbilityType.FireLaser => true,
            _ => false
        };

        private bool IsPositionBlocked(Vector3 position)
        {
            if (_entityController == null || _entityController.Hull == null)
                return false;

            Collider2D[] hitColliders = Physics2D.OverlapPointAll(position);
            if (hitColliders.Length == 0) return false;

            GameObject hullGo = _entityController.Hull.gameObject;
            var equipments = _entityController.Hull.equipments;

            foreach (var hitCollider in hitColliders)
            {
                if (hitCollider == null) continue;
                GameObject hitGo = hitCollider.gameObject;

                if (hitGo == hullGo) return true;

                if (equipments != null)
                    foreach (var equipment in equipments)
                        if (equipment != null && hitGo == equipment.gameObject) 
                            return true;
            }

            return false;
        }
    }
}