#pragma once
#include <cmath>
#include "../ECSCore/ComponentStorage/ComponentStorage.h"
#include "../ECSCore/IntentStorage/IntentStorage.h"

class WorldImpactIntentSystem
{
private:
    IntentStorage* _intentStorage       = nullptr;
    ComponentStorage* _componentStorage = nullptr;

public:
    WorldImpactIntentSystem(IntentStorage* intentStorage, ComponentStorage* componentStorage)
        : _intentStorage(intentStorage), _componentStorage(componentStorage)
    {
    }

    void update()
    {
        if (_intentStorage == nullptr || _componentStorage == nullptr)
            return;

        auto& impactPool       = _componentStorage->GetWorldImpactPool();
        auto& impactIntentPool = _intentStorage->GetWorldImpactIntentPool();
        const auto& entities   = impactPool.entities();
        auto& components       = impactPool.components();

        for (size_t i = 0; i < entities.size(); ++i)
        {
            WorldImpactComponent& comp = components[i];
            if (std::fabs(comp.pendingDx) > 1e-6f || std::fabs(comp.pendingDy) > 1e-6f)
            {
                const Entity e = entities[i];
                const WorldImpactIntent wIntent{comp.pendingDx, comp.pendingDy};
                if (auto* existing = impactIntentPool.get(e))
                {
                    *existing = wIntent;
                }
                else
                {
                    impactIntentPool.add(e, wIntent);
                }
                comp.pendingDx = 0.0f;
                comp.pendingDy = 0.0f;
            }
        }
    }
};
