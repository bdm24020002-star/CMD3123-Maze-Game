using UnityEngine;
using UnityEngine.EventSystems;

public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    // 供外部读取当前是否正在按住
    public bool isPressed { get; private set; }

    // 手指按下时触发
    public void OnPointerDown(PointerEventData eventData)
    {
        isPressed = true;
    }

    // 手指抬起时触发
    public void OnPointerUp(PointerEventData eventData)
    {
        isPressed = false;
    }
}