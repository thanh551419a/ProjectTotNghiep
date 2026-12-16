# /****************************************************************************
# Copyright (c) 2013-2014 cocos2d-x.org
# Copyright (c) 2019-present Axmol Engine contributors (see AUTHORS.md).
#
# https://axmol.dev/
#
# Permission is hereby granted, free of charge, to any person obtaining a copy
# of this software and associated documentation files (the "Software"), to deal
# in the Software without restriction, including without limitation the rights
# to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
# copies of the Software, and to permit persons to whom the Software is
# furnished to do so, subject to the following conditions:

# The above copyright notice and this permission notice shall be included in
# all copies or substantial portions of the Software.

# THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
# IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
# FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
# AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
# LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
# OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
# THE SOFTWARE.
# ****************************************************************************/

cmake_minimum_required(VERSION 3.22...4.1)

set(APP_NAME MyGame)

project(${APP_NAME})

if(XCODE)
  set(CMAKE_XCODE_GENERATE_TOP_LEVEL_PROJECT_ONLY TRUE)
endif()

set(_is_axmol_embed FALSE)
set(_AX_USE_PREBUILT FALSE)

set(CMAKE_MODULE_PATH
  ${CMAKE_CURRENT_SOURCE_DIR}/cmake/modules
)

# NOTE: The order of the cmake module "include(AXGame...)" statements matters
include(AXGameEngineOptions)
include(AXGameEngineSetup)

# The common cross-platforms source files and header files (excluding Unity standalone Simulation DLL/Test harness)
file(GLOB_RECURSE GAME_HEADER
  Source/*.h Source/*.hpp
)
# Core Simulation chạy TRONG Scene Axmol (MainScene giữ một SimulationRuntime).
# Chỉ bỏ test, tool và các thư mục build Android/DLL của core.
list(FILTER GAME_HEADER EXCLUDE REGEX "[/\\\\]Source[/\\\\]Simulation[/\\\\](Tools|build[^/\\\\]*)[/\\\\]|[/\\\\]Source[/\\\\]Simulation[/\\\\][^/\\\\]*Test\\.cpp$")

file(GLOB_RECURSE GAME_SOURCE
  Source/*.cpp Source/*.c
)
list(FILTER GAME_SOURCE EXCLUDE REGEX "[/\\\\]Source[/\\\\]Simulation[/\\\\](Tools|build[^/\\\\]*)[/\\\\]|[/\\\\]Source[/\\\\]Simulation[/\\\\][^/\\\\]*Test\\.cpp$")

set(GAME_INC_DIRS
  "${CMAKE_CURRENT_SOURCE_DIR}/Source"
  "${_AX_ROOT}/axmol"
)

set(content_folder
  "${CMAKE_CURRENT_SOURCE_DIR}/Content"
)

if(APPLE)
  ax_mark_multi_resources(common_content_files RES_TO "Resources" FOLDERS ${content_folder})
elseif(WINDOWS)
  ax_mark_multi_resources(common_content_files RES_TO "Content" FOLDERS ${content_folder})
endif()

include(AXGameSourceSetup)

# mark app complie info and libs info
set(APP_SOURCES
  ${GAME_HEADER}
  ${GAME_SOURCE}
)

if(LINUX OR MACOSX OR WINDOWS)
  option(_AX_TESTS "Enable doctest" OFF)
endif()

if(_AX_TESTS)
  set(TEST_TARGET_NAME "${APP_NAME}_test")

  file(GLOB_RECURSE TEST_HEADER CONFIGURE_DEPENDS
    Tests/*.h Tests/*.hpp
  )
  list(APPEND TEST_HEADER ${GAME_HEADER})

  file(GLOB_RECURSE TEST_SOURCE CONFIGURE_DEPENDS
    Tests/*.cpp Tests/*.c
  )
  list(APPEND TEST_SOURCE ${GAME_SOURCE})

  set(TEST_TARGET_SOURCES
    ${APP_SOURCES}
    ${TEST_HEADER}
    ${TEST_SOURCE}
  )

 set(TEST_INC_DIRS
   "${CMAKE_CURRENT_SOURCE_DIR}/Tests"
   "${CMAKE_CURRENT_SOURCE_DIR}/Source"
 )
endif()

include(AXGameTargetSetup)

# mark app resources, resource will be copy auto after mark
ax_setup_app_config(${APP_NAME})

if(_AX_TESTS)
  ax_setup_app_config(${TEST_TARGET_NAME} CONSOLE)
endif()

# Add any libraries you need to link to the project after this point
target_compile_definitions(${APP_NAME} PRIVATE AXMOL_ENABLED)
target_compile_definitions(${APP_NAME} PRIVATE AXLOG=AXLOGI GAME_VERSION="merged" SIM_BUILD_DLL)

# Default Platform-specific setup
include(AXGamePlatformSetup)

# Make sure the AXGameFinalSetup is included at the end of this file
include(AXGameFinalSetup)

# ---------------------------------------------------------------------------------------------
# [Train] MatchRunner: môi trường tự sinh dữ liệu cho repo AI (Headless/MatchRunner.cpp).
# Exe console KHÔNG dùng Axmol: chỉ lõi SimulationRuntime (đúng danh sách file của DLL Unity,
# Source/Simulation/CMakeLists.txt) + AI + DatasetLogger. Bot luật (trái) vs bot ML (phải), log schema v3.
# Model biên dịch sẵn: Source/AI/GeneratedAuto/ (vòng tự học ghi đè), chưa có thì Source/AI/Generated/.
# Model đọc lúc chạy: biến môi trường SPIKE_MODEL_FILE=<file .bin> (ưu tiên hơn header).
# ---------------------------------------------------------------------------------------------
option(SPIKE_BUILD_MATCH_RUNNER "Build MatchRunner (bot-vs-bot khong cua so, khong Axmol)" ON)
if(SPIKE_BUILD_MATCH_RUNNER)
  set(_core "${CMAKE_CURRENT_SOURCE_DIR}/Source")
  set(MATCH_RUNNER_SOURCES
    Headless/MatchRunner.cpp
    ${_core}/System/DatasetLogger.cpp
    ${_core}/AI/MlFeaturesV1.cpp
    ${_core}/AI/MlFeaturesV2.cpp
    ${_core}/AI/ModelFile.cpp
    ${_core}/Simulation/SpikeNativeApi.cpp
    ${_core}/Simulation/SimulationApi.cpp
    ${_core}/Simulation/SimulationRuntime.cpp
    ${_core}/Simulation/Diagnostics/SimSnapshotJson.cpp
    ${_core}/Simulation/Diagnostics/SimDiagnostics.cpp
    ${_core}/Input/InputMapping.cpp
    ${_core}/ECSCore/ComponentStorage/ComponentStorage.cpp
    ${_core}/System/FramePreparationSystem.cpp
    ${_core}/System/PlayerInputSystem.cpp
    ${_core}/System/Player2InputSystem.cpp
    ${_core}/System/AIInputSystem.cpp
    ${_core}/System/UpdateCharacterActionStateSystem.cpp
    ${_core}/System/JumpStartSystem.cpp
    ${_core}/System/UpdateTrajectory.cpp
    ${_core}/System/VelocityIntentSystem.cpp
    ${_core}/System/GameRuleEvaluationSystem.cpp
    ${_core}/System/Trajectory/TrajectoryMath.cpp
    ${_core}/System/Trajectory/TrajectoryUpdate.cpp
    ${_core}/System/Trajectory/RallyStateUtils.cpp
    ${_core}/System/Trajectory/UpdateTrajectoryFromIntent.cpp
    ${_core}/System/Trajectory/UpdateTrajectoryByCollision.cpp
  )
  add_executable(MatchRunner ${MATCH_RUNNER_SOURCES})
  set_target_properties(MatchRunner PROPERTIES
    CXX_STANDARD 20 CXX_STANDARD_REQUIRED ON
    RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/runner")
  target_include_directories(MatchRunner PRIVATE "${_core}" "${_core}/ThirdParty")

  execute_process(
    COMMAND git rev-parse --short HEAD
    WORKING_DIRECTORY ${CMAKE_CURRENT_SOURCE_DIR}
    OUTPUT_VARIABLE GAME_GIT_SHA
    OUTPUT_STRIP_TRAILING_WHITESPACE
    ERROR_QUIET)
  if(NOT GAME_GIT_SHA)
    set(GAME_GIT_SHA "unknown")
  endif()

  set(_auto_model "${_core}/AI/GeneratedAuto/spike_ai_action_random_forest.h")
  if(NOT EXISTS "${_auto_model}")
    set(_auto_model "${_core}/AI/Generated/spike_ai_action_random_forest.h")
  endif()
  target_compile_definitions(MatchRunner PRIVATE
    SIM_BUILD_DLL _CRT_SECURE_NO_WARNINGS
    GAME_VERSION="core-${GAME_GIT_SHA}-runner"
    SPIKE_AI_ACTION_MODEL_HEADER="${_auto_model}")
  if(MSVC)
    target_compile_options(MatchRunner PRIVATE /utf-8 /bigobj)
  endif()
  message(STATUS "MatchRunner model = ${_auto_model}")

  # [Replay] ReplayRunner: mô phỏng lại một trận từ file JSON input (Headless/ReplayRunner.cpp), cùng lõi
  # với MatchRunner. ReplayFileTest: unit test phần đọc file JSON.
  set(REPLAY_RUNNER_SOURCES ${MATCH_RUNNER_SOURCES})
  list(REMOVE_ITEM REPLAY_RUNNER_SOURCES Headless/MatchRunner.cpp)
  list(APPEND REPLAY_RUNNER_SOURCES
    Headless/ReplayRunner.cpp
    Headless/Replay/ReplayFile.cpp
    Headless/Replay/ReplayDriver.cpp)
  add_executable(ReplayRunner ${REPLAY_RUNNER_SOURCES})
  add_executable(ReplayFileTest Headless/Replay/ReplayFileTest.cpp Headless/Replay/ReplayFile.cpp)
  foreach(_t ReplayRunner ReplayFileTest)
    set_target_properties(${_t} PROPERTIES
      CXX_STANDARD 20 CXX_STANDARD_REQUIRED ON
      RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/runner")
    target_include_directories(${_t} PRIVATE "${_core}" "${_core}/ThirdParty" "${CMAKE_CURRENT_SOURCE_DIR}/Headless")
    target_compile_definitions(${_t} PRIVATE
      SIM_BUILD_DLL _CRT_SECURE_NO_WARNINGS
      GAME_VERSION="core-${GAME_GIT_SHA}-runner"
      SPIKE_AI_ACTION_MODEL_HEADER="${_auto_model}")
    if(MSVC)
      target_compile_options(${_t} PRIVATE /utf-8 /bigobj)
    endif()
  endforeach()
endif()
