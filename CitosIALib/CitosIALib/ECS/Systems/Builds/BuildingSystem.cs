using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using CitosIALib.Agents;
using CitosIALib.ECS.Components;
using CitosIALib.Tools;

namespace CitosIALib.ECS.Systems
{
    public sealed class BuildingSystem : ECSSystem
    {
        private ConcurrentDictionary<uint, ConstructionProgressComponent> constructionProgressComponents;
        private ConcurrentDictionary<uint, EntityTypeComponent> entityTypeComponents;
        private ConcurrentDictionary<uint, FSMComponent> fsmComponents;

        private ConcurrentBag<uint> entityExecute;

        public override void Initialize()
        {
            entityExecute = new ConcurrentBag<uint>();
        }

        public override void PreExecute(float deltaTime)
        {
            constructionProgressComponents = EcsManager.GetComponents<ConstructionProgressComponent>();
            entityTypeComponents = EcsManager.GetComponents<EntityTypeComponent>();
            fsmComponents =  EcsManager.GetComponents<FSMComponent>();

            foreach (KeyValuePair<uint, ConstructionProgressComponent> pair in constructionProgressComponents)
            {
                if (!pair.Value.Completed)
                {
                    continue;
                }

                if (pair.Value.ProgressPercent < 100f)
                {
                    continue;
                }

                entityExecute.Add(pair.Key);
            }
        }

        public override void Execute(float deltaTime)
        {
            Parallel.ForEach(entityExecute, entity =>
            {
                if (EcsManager.HasComponent<DestroyComponent>(entity))
                {
                    return;
                }

                if (entityTypeComponents[entity].EntityType == EntityType.ConstructionSite)
                {
                    EcsManager.AddComponent(entity, new DestroyComponent());
                }
                else if (entityTypeComponents[entity].EntityType == EntityType.Caravan)
                {
                    EcsManager.RemoveComponent<ConstructionProgressComponent>(entity);
                    fsmComponents[entity].transitionTransitionsFlag = TransitionsFlags.ToIdle;
                }
                else
                {
                    Log.LogMessage("Error another entity have a constructionProgressComponents");
                }
            });
        }

        public override void PostExecute(float deltaTime)
        {
            constructionProgressComponents = null;
            entityTypeComponents = null;
            fsmComponents = null;

            entityExecute.Clear();
        }

        public override void Dispose()
        {
            constructionProgressComponents = null;

            entityExecute = null;
        }
    }
}