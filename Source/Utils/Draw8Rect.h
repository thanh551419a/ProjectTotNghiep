#pragma once
#include <axmol.h>
#include "AxmolCompat.h"
#include "ObjectData.h"
#include "../System/TrajectoryTestConfig.h"

#include "../ECSCore/ComponentStorage/ComponentStorage.h"
#pragma once

#include <axmol.h>

#include <cerrno>
#include <cstdlib>
#include <cstdio>
#include <string>

#include "ObjectData.h"
#include "../System/TrajectoryTestConfig.h"
#include "../ECSCore/ComponentStorage/ComponentStorage.h"
using namespace ax;
inline ax::Vec2 ToAxVec2(const SimMath::Vec2& v)
{
    return ax::Vec2(v.x, v.y);
}

inline std::pair<int, int> GetPreviousXY(int x, int y)
{
    y--;

    if (y == -1)
    {
        y = 4;
        x--;
    }

    if (x == -1)
    {
        x = 4;
    }

    return {x, y};
}
inline void Draw8Rect(ax::DrawNode* _node, const ObjectData* data, ComponentStorage* componentStorage)
{
    for (int i = 0; i < 8; i++)
    {
        SimMath::Vec2 p = data[i].pos;
        SimMath::Size s = data[i].size;

        if (i != 0 && i != 3 && i != 6 && i != 7)
            continue;

        // =====================================================
        // RECT
        // =====================================================

        ax::Vec2 v[4] = {{p.x, p.y}, {p.x + s.x, p.y}, {p.x + s.x, p.y + s.y}, {p.x, p.y + s.y}};
        _node->drawPoly(v, 4, true, Color4F::RED);

        // =====================================================
        // DETECTION AREA
        // =====================================================

        if (i == GameConfig::PLAYER || i == GameConfig::OPPONENT_1)
        {
            const ax::Vec2 supportCenter(
                p.x + s.x * 0.5f + (s.x * SystemConfig::HEIGHT_PERCENT_CHANGE) / 200.0f,
                p.y + s.y * 0.5f + (s.y * SystemConfig::WIDTH_PERCENT_CHANGE) / 200.0f);

            const float defStat    = componentStorage ? componentStorage->GetCharacterDefenseStat(i)
                                                      : SystemConfig::BASE_DEFENSE_STAT;
            const float defRatio   = (SystemConfig::BASE_DEFENSE_STAT > 0.0f)
                                         ? (defStat / SystemConfig::BASE_DEFENSE_STAT)
                                         : 1.0f;
            const float bumpRadius = SystemConfig::DISTANCE_DETECTION_BUMP * defRatio * s.y / 100.0f;
            const float setRadius  = SystemConfig::DISTANCE_DETECTION_SET * s.y / 100.0f;

            // Set (100%)
            _node->drawCircle(supportCenter, setRadius, 0.0f, 64, false, Color4F::BLUE);

            // Bump (42% * def/100)
            _node->drawCircle(supportCenter, bumpRadius, 0.0f, 64, false, Color4F::GREEN);

            // Spike Shoulder-Pivot Facing-Aware Fan (cy = 0.78*h, <= 48%, [-25° .. +135°])
            const ax::Vec2 shoulderCenter(
                p.x + s.x * 0.5f,
                p.y + s.y * (0.5f + 0.005f * SystemConfig::SPIKE_HEIGHT_PERCENT_CHANGE));
            const float spikeRadius = SystemConfig::MAX_SPIKE_DISTANCE * s.y / 100.0f;
            const float facingSign  = (i < ChunkConfig::CHARACTER_PER_MATCH / 2) ? 1.0f : -1.0f;

            constexpr int kFanSegments = 32;
            ax::Vec2 prevPt{};
            for (int seg = 0; seg <= kFanSegments; ++seg)
            {
                const float t      = static_cast<float>(seg) / static_cast<float>(kFanSegments);
                const float deg    = SystemConfig::MIN_ANGLE + t * (SystemConfig::MAX_SPIKE_ANGLE - SystemConfig::MIN_ANGLE);
                const float rad    = deg * static_cast<float>(SimMath::PI) / 180.0f;
                const ax::Vec2 curPt(
                    shoulderCenter.x + facingSign * spikeRadius * std::cos(rad),
                    shoulderCenter.y + spikeRadius * std::sin(rad));
                if (seg == 0 || seg == kFanSegments)
                {
                    _node->drawLine(shoulderCenter, curPt, Color4F::RED);
                }
                if (seg > 0)
                {
                    _node->drawLine(prevPt, curPt, Color4F::RED);
                }
                prevPt = curPt;
            }
            _node->drawDot(shoulderCenter, 4.0f, Color4F::RED);
        }

        // =====================================================
        // DIAGONAL LINE
        // =====================================================

        constexpr float LINE_LENGTH = 30.0f;

        ax::Vec2 start = {p.x + s.x, p.y + s.y};
        ax::Vec2 end   = {start.x + LINE_LENGTH, start.y + LINE_LENGTH};

        _node->drawLine(start, end, Color4F::GREEN);

        // =====================================================
        // LABEL
        // =====================================================

        char buffer[128];

        snprintf(buffer, sizeof(buffer), "ID:%d\nX:%.0f\nY:%.0f", i, p.x, p.y);

        auto label = Label::createWithTTF(buffer, "fonts/arial.ttf", 24);

        label->setTextColor(Color4B::WHITE);
        label->setAnchorPoint(ax::Vec2(0.0f, 0.5f));
        label->setPosition(end + ax::Vec2(20.0f, 0.0f));

        _node->addChild(label, 9999);
    }
    //TestTrajectory
    TestTrajectory& trajectoryTest = TestTrajectory::getInstance();
    auto trajectoryXY              = trajectoryTest.GetXYNoUpdate();
    trajectoryXY                   = GetPreviousXY(trajectoryXY.first, trajectoryXY.second);
    auto visibleSize               = Director::getInstance()->getVisibleSize();
    char trajectoryBuffer[128];
    snprintf(trajectoryBuffer, sizeof(trajectoryBuffer), "Testing Trajectory: %d %d", trajectoryXY.first,
             trajectoryXY.second);

    auto trajectoryLabel = Label::createWithTTF(trajectoryBuffer, "fonts/arial.ttf", 40);
    trajectoryLabel->setTextColor(Color4B::YELLOW);
    trajectoryLabel->setAnchorPoint(ax::Vec2(0.0f, 1.0f));
    trajectoryLabel->setPosition(ax::Vec2(visibleSize.width * 0.5f-200.0f, visibleSize.height * 0.5f + 200.0f));  // chỉnh lại nếu cần
    _node->addChild(trajectoryLabel, 9999);
        // =====================================================
    // MATCH SCORE
    // =====================================================

    auto& matchStatePool = componentStorage->GetMatchGamePlayStatePool();
    auto matchState      = matchStatePool.get(DEFAULT_MATCH);

   // ===============================
    // LEFT PLAYER CONTROL
    // ===============================

    auto leftControl = Label::createWithTTF(
        "PLAYER LEFT\n\n"
        "A / D           Move\n"
        "SPACE           Jump / Spike\n"
        "LEFT SHIFT      Bump\n"
        "S               Set\n"
        "T               Serve\n"
        "J               Spike Light\n"
        "K               Spike Medium\n"
        "L               Spike Strong",
        "fonts/arial.ttf", 24);

    leftControl->setTextColor(Color4B::WHITE);
    leftControl->setAnchorPoint(ax::Vec2(0, 1));
    leftControl->setPosition(ax::Vec2(20, visibleSize.height - 150));

    _node->addChild(leftControl, 9999);

    // ===============================
    // RIGHT PLAYER CONTROL
    // ===============================

    // =====================================================
    // MATCH SCORE
    // =====================================================
    auto rightControl = Label::createWithTTF(
        "PLAYER RIGHT\n\n"
        "LEFT / RIGHT    Move\n"
        "UP              Jump / Spike\n"
        "DOWN            Bump\n"
        "/               Set\n"
        "RIGHT SHIFT     Serve\n"
        ";               Spike Light\n"
        "'               Spike Medium\n"
        "ENTER           Spike Strong",
        "fonts/arial.ttf", 24);

    rightControl->setTextColor(Color4B::WHITE);
    rightControl->setAnchorPoint(ax::Vec2(1, 1));
    rightControl->setPosition(ax::Vec2(visibleSize.width - 20, visibleSize.height - 150));

    _node->addChild(rightControl, 9999);

    char scoreBuffer[64];
    snprintf(scoreBuffer, sizeof(scoreBuffer), "LEFT %d : %d RIGHT", matchState->leftScore, matchState->rightScore);

    auto scoreLabel = Label::createWithTTF(scoreBuffer, "fonts/arial.ttf", 40);
    scoreLabel->setTextColor(Color4B::YELLOW);
    scoreLabel->setAnchorPoint(ax::Vec2(0.5f, 1.0f));
    scoreLabel->setPosition(ax::Vec2(visibleSize.width * 0.5f, visibleSize.height - 20));

    _node->addChild(scoreLabel, 9999);
    
    //Sprite* sp = Sprite::create("res/ball.png");
    //sp->setAnchorPoint(ax::Vec2(0.5, 0.5));
    //sp->setPosition(Vec2(visibleSize.width * 0.5f, visibleSize.height * 0.5f));
    //_node->addChild(sp, 9999);
}
