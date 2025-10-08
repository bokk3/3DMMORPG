#!/bin/bash

# Unity 3D MMORPG Build Script
# Builds the game for multiple platforms with proper networking configuration

echo "🎮 Building Unity 3D MMORPG for all platforms..."

# Configuration
UNITY_PATH="/usr/bin/unity-editor"  # Adjust path as needed
PROJECT_PATH="/home/bokkie/Documents/3DMMORPG"
BUILD_PATH="${PROJECT_PATH}/Builds"

# Create build directories
mkdir -p "${BUILD_PATH}/Windows"
mkdir -p "${BUILD_PATH}/Linux"
mkdir -p "${BUILD_PATH}/Mac"
mkdir -p "${BUILD_PATH}/WebGL"

echo "📁 Build directories created"

# Function to build for a specific platform
build_platform() {
    local platform=$1
    local target_path=$2
    local additional_args=$3
    
    echo "🔨 Building for ${platform}..."
    
    ${UNITY_PATH} \
        -batchmode \
        -quit \
        -projectPath "${PROJECT_PATH}" \
        -buildTarget "${platform}" \
        -buildPath "${target_path}" \
        -executeMethod BuildScript.BuildGame \
        ${additional_args} \
        -logFile "${BUILD_PATH}/${platform}_build.log"
    
    if [ $? -eq 0 ]; then
        echo "✅ ${platform} build completed successfully"
    else
        echo "❌ ${platform} build failed - check ${BUILD_PATH}/${platform}_build.log"
    fi
}

# Build Windows (Client + Server)
build_platform "StandaloneWindows64" "${BUILD_PATH}/Windows/MMORPGClient.exe"
build_platform "StandaloneWindows64" "${BUILD_PATH}/Windows/MMORPGServer.exe" "-server"

# Build Linux (Client + Server)
build_platform "StandaloneLinux64" "${BUILD_PATH}/Linux/MMORPGClient.x86_64"
build_platform "StandaloneLinux64" "${BUILD_PATH}/Linux/MMORPGServer.x86_64" "-server"

# Build Mac (Client)
build_platform "StandaloneOSX" "${BUILD_PATH}/Mac/MMORPG.app"

# Build WebGL (Client only)
build_platform "WebGL" "${BUILD_PATH}/WebGL"

echo "🚀 All builds completed!"
echo "📊 Build Summary:"
echo "   Windows: ${BUILD_PATH}/Windows/"
echo "   Linux: ${BUILD_PATH}/Linux/"
echo "   Mac: ${BUILD_PATH}/Mac/"
echo "   WebGL: ${BUILD_PATH}/WebGL/"

# Make Linux executables executable
chmod +x "${BUILD_PATH}/Linux/MMORPGClient.x86_64"
chmod +x "${BUILD_PATH}/Linux/MMORPGServer.x86_64"

echo "✨ Build script completed!"