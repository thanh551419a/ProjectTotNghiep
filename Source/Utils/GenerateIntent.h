#pragma once
#include "SimLog.h"
#include "../ECSCore/ComponentStorage/ComponentStorage.h"
#include "ObjectData.h"
#include "GetData.h"
#include "../input/InputListener.h"
#include "../Config/System/SystemConf.h"
#include "../Config/Match/BigRect.h"
#include "../System/PlayerInputSystem.h"
#include "../ECSCore/IntentStorage/IntentStorage.h"
#include "../System/AIInputSystem.h"
#include "../System/VelocityIntentSystem.h"
#include "../System/JumpStartSystem.h"
#include "../System/WorldImpactIntentSystem.h"
#include "../System/Trajectory/UpdateTrajectoryFromIntent.h"
#include "../System/UpdateCharacterActionStateSystem.h"
#include "../System/Player2InputSystem.h"
#include "../Config/Match/MatchRuleConfig.h"
#include "../System/UpdateTrajectory.h"
class GenerateIntent
{
private:
    IntentStorage* _intentStorage = nullptr;
    Player2InputSystem* player2InputSystem = nullptr;
    ComponentStorage* _componentStorage    = nullptr;
    PlayerInputSystem* playerInputSystem   = nullptr;
    AIInputSystem* aiInputSystem           = nullptr;
    VelocityIntentSystem* velocityIntentSystem = nullptr;
    JumpStartSystem* jumpStartSystem           = nullptr;
    WorldImpactIntentSystem* worldImpactIntentSystem = nullptr;
    UpdateTrajectory* updateTrajectory                                 = nullptr;
    UpdateCharacterActionStateSystem* updateCharacterActionStateSystem = nullptr;
    public:
        GenerateIntent(IntentStorage* intentStorage, ComponentStorage* componentStorage);
        void update(float delta , InputListener::InputFrame input, std::ofstream* logFile);
};
