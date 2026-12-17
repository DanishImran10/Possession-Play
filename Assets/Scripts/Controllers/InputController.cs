using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class InputController : MonoBehaviour
{
    [SerializeField] private LayerMask _ignoreUIWIthlayerMask;

    private Camera _camera;
    private GameController _gameController;
    private readonly List<RaycastResult> _raycastResults = new();
    private bool _isInitialized;

    public void Initialize(Camera camera, GameController gameController)
    {
        _camera = camera;
        _gameController = gameController;

        _isInitialized = true;
    }

    public void Update()
    {
        if (!_isInitialized)
            return;

        Tick();
    }

    public void Tick()
    {
        if (Input.GetMouseButtonDown(0))
            HandlePointer(Input.mousePosition);

        // Touch support
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
                HandlePointer(touch.position);
        }
    }

    private void HandlePointer(Vector2 screenPosition)
    {
        // Ignore input if pointer is over UI.
        if (IsPointerOverBlockingUI(screenPosition))
            return;

        Ray ray = _camera.ScreenPointToRay(screenPosition);

        // The grid lies on the XZ plane at this Y coordinate.
        Plane gridPlane = new Plane(Vector3.up, _gameController.transform.position);

        if (gridPlane.Raycast(ray, out float distance))
        {
            Vector3 worldPosition = ray.GetPoint(distance);
            Vector3 localPosition = _gameController.transform.InverseTransformPoint(worldPosition);

            _gameController.InputClickReceived(localPosition);
        }
    }

    private bool IsPointerOverBlockingUI(Vector2 screenPosition)
    {
        PointerEventData pointerData =
            new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };

        _raycastResults.Clear();

        EventSystem.current.RaycastAll(pointerData, _raycastResults);

        foreach (RaycastResult result in _raycastResults)
        {
            // Ignore world-space canvases belonging to grid objects.
            if ((_ignoreUIWIthlayerMask.value & (1 << result.gameObject.layer)) != 0)
                continue;

            return true;
        }

        return false;
    }
}
