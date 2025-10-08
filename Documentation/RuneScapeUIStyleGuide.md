# RuneScape UI Style Guide

## Kleurenschema

### Primaire Kleuren
- **Goud**: #D4AF37 (voor highlights en buttons)
- **Donkerbruin**: #3D2914 (voor achtergronden)
- **Lichtbruin**: #8B4513 (voor panels)
- **Rood**: #CC0000 (voor errors en danger)
- **Groen**: #228B22 (voor success messages)
- **Blauw**: #4169E1 (voor info en links)

### Secundaire Kleuren
- **Ivoor**: #FFFFF0 (voor tekst)
- **Donkergrijs**: #2F2F2F (voor borders)
- **Lichtgoud**: #FFD700 (voor hover effects)
- **Donkerrood**: #8B0000 (voor pressed buttons)

## Typography

### Fonts
- **Primary**: "Trajan Pro" of "Cinzel" (voor headers)
- **Secondary**: "Georgia" of "Times New Roman" (voor body text)
- **Monospace**: "Courier New" (voor stats en numbers)

### Font Sizes
- **Header**: 24-32px
- **Subheader**: 18-22px
- **Body**: 14-16px
- **Caption**: 12px

## UI Elements

### Buttons
```css
Normal State:
- Background: Linear gradient(#D4AF37, #B8860B)
- Border: 2px solid #8B4513
- Text: #2F2F2F
- Font-weight: Bold
- Border-radius: 4px
- Box-shadow: inset 0 1px 0 #FFD700

Hover State:
- Background: Linear gradient(#FFD700, #D4AF37)
- Border: 2px solid #CD853F
- Glow: 0 0 10px #FFD700

Pressed State:
- Background: Linear gradient(#B8860B, #DAA520)
- Border: 2px solid #8B4513
- Transform: translateY(1px)
```

### Input Fields
```css
Normal State:
- Background: #FFFFF0
- Border: 2px inset #8B4513
- Text: #2F2F2F
- Padding: 8px 12px
- Border-radius: 2px

Focus State:
- Border: 2px solid #D4AF37
- Glow: 0 0 5px #D4AF37
- Background: #FFFFFF
```

### Panels
```css
Main Panel:
- Background: Linear gradient(#8B4513, #A0522D)
- Border: 3px outset #CD853F
- Border-radius: 8px
- Box-shadow: 
  - inset 0 1px 0 #DEB887
  - 0 4px 8px rgba(0,0,0,0.3)

Header Panel:
- Background: Linear gradient(#D4AF37, #B8860B)
- Border-bottom: 2px solid #8B4513
- Text: #2F2F2F
- Font-weight: Bold
```

## Layout Specifications

### Login Panel
```
Dimensions: 400x500px
Position: Center screen
Elements:
- Logo/Title: Top, 60px height
- Username field: 40px height, 320px width
- Password field: 40px height, 320px width
- Remember me: Checkbox + label
- Login button: 50px height, 150px width
- Register button: 40px height, 100px width
- Exit button: 40px height, 80px width
- Status text: Bottom, 30px height
```

### Character Selection Panel
```
Dimensions: 600x700px
Position: Center screen
Elements:
- Welcome header: Top, 50px height
- Character list: 400x400px scrollable area
- Create button: 45px height, 120px width
- Delete button: 45px height, 120px width
- Play button: 55px height, 150px width (highlighted)
- Logout button: 35px height, 100px width
```

## Animation Effects

### Button Animations
```css
Hover: 
- Scale: 1.05
- Duration: 0.2s
- Easing: ease-out

Click:
- Scale: 0.95
- Duration: 0.1s
- Easing: ease-in
```

### Panel Transitions
```css
Fade In:
- Opacity: 0 to 1
- Duration: 0.3s
- Easing: ease-in-out

Slide In:
- Transform: translateY(-20px) to translateY(0)
- Duration: 0.4s
- Easing: ease-out
```

### Status Text Animations
```css
Success Message:
- Color: Fade from transparent to green
- Scale: 0.8 to 1.0
- Duration: 0.5s

Error Message:
- Color: Fade from transparent to red
- Shake: translateX(-5px) to translateX(5px) x3
- Duration: 0.6s
```

## Visual Effects

### Glow Effects
```css
Button Hover Glow:
- Color: #FFD700
- Blur: 10px
- Spread: 2px
- Opacity: 0.8

Focus Glow:
- Color: #D4AF37
- Blur: 5px
- Spread: 1px
- Opacity: 0.6
```

### Texture Patterns
```
Background Texture:
- Leather/parchment pattern
- Subtle noise overlay
- Opacity: 0.1-0.2

Border Texture:
- Metal/carved wood effect
- Normal map for depth
- Highlight/shadow gradients
```

## Responsive Design

### Breakpoints
- Desktop: 1920x1080 (base)
- Laptop: 1366x768
- Tablet: 1024x768
- Mobile: 375x667 (minimum)

### Scaling Rules
```css
Desktop (100%):
- Font sizes: as specified
- Panel sizes: as specified
- Margins: 20px

Laptop (85%):
- Scale factor: 0.85
- Maintain aspect ratios
- Reduce margins: 15px

Tablet (70%):
- Scale factor: 0.70
- Stack panels vertically
- Increase touch targets

Mobile (50%):
- Scale factor: 0.50
- Single column layout
- Full-width elements
```

## Asset Requirements

### Textures Needed
1. **leather_background.png** (512x512)
2. **metal_border.png** (64x64, tileable)
3. **button_normal.png** (200x50)
4. **button_hover.png** (200x50)
5. **button_pressed.png** (200x50)
6. **panel_bg.png** (400x400)
7. **input_field.png** (300x40)
8. **scroll_bar.png** (20x100)

### Icons Needed
1. **login_icon.png** (32x32)
2. **register_icon.png** (32x32)
3. **character_icon.png** (32x32)
4. **delete_icon.png** (24x24)
5. **play_icon.png** (48x48)
6. **exit_icon.png** (24x24)
7. **settings_icon.png** (24x24)

### Fonts Required
1. **Trajan Pro** (or similar fantasy font)
2. **Georgia Bold** (for body text)
3. **Courier New** (for monospace)

## Implementation Notes

### Unity UI Components
- Use **Image** components with **9-slice sprites** for scalable panels
- Use **TextMeshPro** for all text rendering
- Use **Button** components with **Transition: SpriteSwap**
- Use **ScrollRect** for character lists
- Use **CanvasGroup** for fade transitions

### Performance Considerations
- Use **UI Object Pooling** for character list items
- Implement **LOD system** for background elements
- Use **Sprite Atlases** to reduce draw calls
- Cache **Material instances** for glow effects

### Accessibility
- High contrast mode support
- Keyboard navigation
- Screen reader compatibility
- Colorblind-friendly alternatives

---

This style guide ensures a consistent RuneScape-inspired aesthetic throughout the login system! 🏰✨