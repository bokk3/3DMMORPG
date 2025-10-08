using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

namespace MMORPG.Combat
{
    public class DamageNumber : MonoBehaviour
    {
        [Header("UI Components")]
        public TextMeshProUGUI damageText;
        public Animation numberAnimation;
        
        [Header("Colors")]
        public Color physicalDamageColor = Color.red;
        public Color magicalDamageColor = Color.blue;
        public Color healingColor = Color.green;
        public Color criticalColor = Color.yellow;
        public Color dodgeColor = Color.gray;
        public Color blockColor = Color.orange;
        
        [Header("Animation Settings")]
        public float floatSpeed = 2f;
        public float floatHeight = 3f;
        public float fadeTime = 2f;
        public AnimationCurve scaleCurve = AnimationCurve.EaseInOut(0, 0.5f, 1, 1.5f);
        public AnimationCurve alphaCurve = AnimationCurve.EaseInOut(0, 1f, 1, 0f);
        
        private Canvas worldCanvas;
        private CanvasGroup canvasGroup;
        private RectTransform rectTransform;
        
        void Awake()
        {
            // Create world space canvas for this damage number
            GameObject canvasObj = new GameObject("DamageNumberCanvas");
            canvasObj.transform.SetParent(transform);
            
            worldCanvas = canvasObj.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.worldCamera = Camera.main;
            
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 10f;
            
            canvasGroup = canvasObj.AddComponent<CanvasGroup>();
            rectTransform = canvasObj.GetComponent<RectTransform>();
            rectTransform.sizeDelta = new Vector2(200, 100);
            
            // Create text component
            GameObject textObj = new GameObject("DamageText");
            textObj.transform.SetParent(canvasObj.transform, false);
            
            damageText = textObj.AddComponent<TextMeshProUGUI>();
            damageText.text = "0";
            damageText.fontSize = 24;
            damageText.fontStyle = FontStyles.Bold;
            damageText.alignment = TextAlignmentOptions.Center;
            
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
        }
        
        public void ShowDamage(DamageInfo damageInfo)
        {
            SetupDamageDisplay(damageInfo);
            StartCoroutine(AnimateDamageNumber());
        }
        
        void SetupDamageDisplay(DamageInfo damageInfo)
        {
            // Set text and color based on damage type
            if (damageInfo.isDodged)
            {
                damageText.text = "DODGE!";
                damageText.color = dodgeColor;
                damageText.fontSize = 20;
            }
            else if (damageInfo.isBlocked)
            {
                damageText.text = $"BLOCK {damageInfo.damage}";
                damageText.color = blockColor;
                damageText.fontSize = 18;
            }
            else
            {
                damageText.text = damageInfo.damage.ToString();
                
                // Set color based on damage type
                switch (damageInfo.damageType)
                {
                    case DamageType.Physical:
                        damageText.color = damageInfo.isCritical ? criticalColor : physicalDamageColor;
                        break;
                    case DamageType.Magical:
                        damageText.color = damageInfo.isCritical ? criticalColor : magicalDamageColor;
                        break;
                    case DamageType.Healing:
                        damageText.color = healingColor;
                        damageText.text = "+" + damageText.text;
                        break;
                    case DamageType.True:
                        damageText.color = Color.white;
                        break;
                }
                
                // Adjust size for critical hits
                if (damageInfo.isCritical)
                {
                    damageText.fontSize = 32;
                    damageText.text += "!";
                }
            }
            
            // Position the canvas at hit position
            Vector3 worldPos = damageInfo.hitPosition + Vector3.up * 2f;
            transform.position = worldPos;
            
            // Face the camera
            if (Camera.main != null)
            {
                transform.LookAt(Camera.main.transform);
                transform.Rotate(0, 180, 0); // Flip to face camera properly
            }
        }
        
        IEnumerator AnimateDamageNumber()
        {
            Vector3 startPos = transform.position;
            Vector3 endPos = startPos + Vector3.up * floatHeight;
            
            float elapsedTime = 0f;
            
            while (elapsedTime < fadeTime)
            {
                float progress = elapsedTime / fadeTime;
                
                // Move upward
                transform.position = Vector3.Lerp(startPos, endPos, progress * floatSpeed);
                
                // Scale animation
                float scale = scaleCurve.Evaluate(progress);
                rectTransform.localScale = Vector3.one * scale;
                
                // Fade out
                float alpha = alphaCurve.Evaluate(progress);
                canvasGroup.alpha = alpha;
                
                // Add some random horizontal drift
                Vector3 drift = new Vector3(
                    Mathf.Sin(elapsedTime * 3f) * 0.5f,
                    0,
                    Mathf.Cos(elapsedTime * 2f) * 0.3f
                );
                transform.position += drift * Time.deltaTime;
                
                elapsedTime += Time.deltaTime;
                yield return null;
            }
            
            // Animation complete, destroy the object
            Destroy(gameObject);
        }
        
        void Update()
        {
            // Always face the camera
            if (Camera.main != null && worldCanvas != null)
            {
                transform.LookAt(Camera.main.transform);
                transform.Rotate(0, 180, 0);
            }
        }
    }
}