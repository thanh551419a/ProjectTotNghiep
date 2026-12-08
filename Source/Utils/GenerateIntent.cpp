#include "GenerateIntent.h"
#include <fstream>
#include <algorithm>
GenerateIntent::GenerateIntent(IntentStorage* intentStorage , ComponentStorage* componentStorage)
{
    _intentStorage = intentStorage; 
    _componentStorage = componentStorage;
    playerInputSystem  = new PlayerInputSystem(_intentStorage , componentStorage);
    player2InputSystem = new Player2InputSystem(_intentStorage, _componentStorage);
    aiInputSystem      = new AIInputSystem(_intentStorage, _componentStorage);
    velocityIntentSystem = new VelocityIntentSystem(_intentStorage, _componentStorage);
    jumpStartSystem      = new JumpStartSystem(_intentStorage, _componentStorage);
    worldImpactIntentSystem = new WorldImpactIntentSystem(_intentStorage, _componentStorage);
    updateTrajectory = new UpdateTrajectory(_intentStorage, _componentStorage);
    updateCharacterActionStateSystem = new UpdateCharacterActionStateSystem(_componentStorage);
    AXLOG("[ProcessInput] storage=%p", (void*)_intentStorage);
}
void GenerateIntent::update(float delta, InputListener::InputFrame input, std::ofstream* logFile)
{
    // DEBUG: kiểm tra input có xuống đúng không
    playerInputSystem->update(delta, input);// sinh Intent muốn di chuyển đi đâu , cần nhận input và ghi vào intent Storage , vậy thì cần phải có con trỏ đến object IntentStorage đưa xuống
    if (MatchRuleConfig::ENABLE_BOT)
    {
        if (!_componentStorage || !_componentStorage->IsTutorialBotDisabled())
            aiInputSystem->update(); // sinh Intent cua AI , dựa trên Intent của player có simulation nhẹ
    }
    else
    {
        player2InputSystem->update(delta, input);
    }
    updateCharacterActionStateSystem->update(delta);
    jumpStartSystem->update(delta);
    worldImpactIntentSystem->update();
    auto data = GetPositionData(_componentStorage);// lấy data
    updateTrajectory->update(data, delta, logFile);
    velocityIntentSystem->update(delta, data);     // sinh Intent của velocity dựa trên Intent của player và AI
}





