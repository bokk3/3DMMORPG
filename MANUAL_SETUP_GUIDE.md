# 🔧 Manual Procedural Demo Setup

## 🎯 **MANUAL SETUP INSTRUCTIONS**

Since the Tools menu isn't appearing, let's set up the procedural demo manually. This is actually very simple!

---

## 📋 **STEP-BY-STEP MANUAL SETUP**

### **Step 1: Create Demo Controller**

1. **In Unity Hierarchy** (left panel), right-click and select:
   - `Create Empty`
   - Name it: `Procedural Demo Controller`

### **Step 2: Add the Scripts**

Select the "Procedural Demo Controller" object and in the **Inspector** (right panel):

1. **Click "Add Component"**
2. **Search for**: `Procedural Test Demo`
3. **Add it**

4. **Click "Add Component" again**  
5. **Search for**: `Procedural Material Generator`
6. **Add it**

7. **Click "Add Component" again**
8. **Search for**: `Procedural Village`  
9. **Add it**

### **Step 3: Configure the Demo**

In the **Procedural Test Demo** component:
- ✅ Check "Auto Generate On Start"
- Set "Regeneration Interval" to `10`
- Leave other settings default

### **Step 4: Set Up Camera**

Your Main Camera should be automatically configured, but if not:
- **Position**: `(0, 15, -30)`
- **Rotation**: `(20, 0, 0)` (looking down at the village)

### **Step 5: Test It!**

**Hit the Play button** ▶️

You should immediately see a medieval village generate!

---

## 🎮 **EXPECTED RESULTS**

When you hit Play, you should see:

✅ **Medieval village** with 8-15 buildings  
✅ **Stone walls, wooden roofs** (realistic materials)  
✅ **Central square** with village well  
✅ **Roads** connecting all buildings  
✅ **Props**: lamp posts, barrels, crates  
✅ **Trees** around the perimeter  
✅ **Rotating camera** showing the village  

---

## 🎯 **CONTROLS WHILE PLAYING**

- **R** - Regenerate entire village
- **Space** - Toggle camera rotation
- **C** - Reset camera position  
- **WASD** - Manual camera movement

---

## 🐛 **TROUBLESHOOTING**

### **"Script can't be loaded" errors:**
1. Wait for Unity to finish compiling (look at bottom-right progress bar)
2. Check **Console** window for any red errors
3. If scripts are missing, they might still be compiling

### **Pink/Magenta materials:**
1. This means shaders failed to compile
2. Check **Console** for shader errors
3. Go to `Assets/Shaders/` and make sure shader files are there

### **Nothing appears when you hit Play:**
1. Check **Console** for errors
2. Make sure all three components are added to the Demo Controller
3. Verify the object is named correctly and in the scene

### **Performance issues:**
1. Village generation might take 1-2 seconds on first run
2. Check that camera is positioned correctly
3. Make sure you're in Play mode

---

## 🎯 **SUCCESS INDICATORS**

You'll know it's working when:

✅ **Village appears** within 2 seconds of hitting Play  
✅ **Buildings look realistic** with proper proportions  
✅ **Materials aren't pink** (should be stone/wood colors)  
✅ **Camera rotates** smoothly around the village  
✅ **Pressing R** generates a completely new village layout  

---

## 📞 **STILL HAVING ISSUES?**

If the manual setup doesn't work:

1. **Check Script Compilation**:
   - Look at bottom-right of Unity
   - Wait for "Compiling..." to finish
   - Check Console for red errors

2. **Verify File Structure**:
   - Scripts should be in `Assets/Scripts/ProceduralGeneration/`
   - Shaders should be in `Assets/Shaders/`
   - Editor script should be in `Assets/Editor/`

3. **Try Reimporting**:
   - Right-click in Project window
   - Select "Reimport All"

---

## 🚀 **NEXT STEPS AFTER SUCCESS**

Once you see your first procedural village:

1. **Experiment**: Press R multiple times to see infinite variations
2. **Customize**: Adjust parameters in the Inspector components  
3. **Expand**: Add more building types and village features
4. **Integrate**: Connect with your MMORPG networking systems

**This procedural system eliminates months of manual asset creation work while providing infinite content variety!** 🏰⚔️✨