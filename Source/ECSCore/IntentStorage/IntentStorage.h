#pragma once
#pragma once

#include "../ComponentPools/ComponentPool.h"
#include "../IntentComponents/CharacterIntent.h"
#include "../IntentComponents/BallIntent.h"
#include "../IntentComponents/VelocityIntent.h"
#include "../IntentComponents/WorldImpactIntent.h"
class IntentStorage
{
public:
    // =========================================
    // PLAYER INTENT
    // =========================================

    ComponentPool<CharacterIntent> characterIntentPool;
    ComponentPool<BallIntent> ballIntentPool;
    ComponentPool<VelocityIntent> velocityIntentPool;
    ComponentPool<WorldImpactIntent> worldImpactIntentPool;

public:
    IntentStorage() = default;

    // =========================================
    // CLEAR ALL INTENTS
    // gọi đầu mỗi frame
    // =========================================

    void clear()
    {
        characterIntentPool.clear();
        ballIntentPool.clear();
        velocityIntentPool.clear();
        worldImpactIntentPool.clear();
    }

    // =========================================
    // GETTERS
    // =========================================

    ComponentPool<CharacterIntent>& GetCharacterIntentPool() { return characterIntentPool; }

    const ComponentPool<CharacterIntent>& GetCharacterIntentPool() const { return characterIntentPool; }

    ComponentPool<BallIntent>& GetBallIntentPool() { return ballIntentPool; }

    const ComponentPool<BallIntent>& GetBallIntentPool() const { return ballIntentPool; }

    ComponentPool<VelocityIntent>& GetVelocityIntentPool() { return velocityIntentPool; }

    const ComponentPool<VelocityIntent>& GetVelocityIntentPool() const { return velocityIntentPool; }

    ComponentPool<WorldImpactIntent>& GetWorldImpactIntentPool() { return worldImpactIntentPool; }

    const ComponentPool<WorldImpactIntent>& GetWorldImpactIntentPool() const { return worldImpactIntentPool; }
};
