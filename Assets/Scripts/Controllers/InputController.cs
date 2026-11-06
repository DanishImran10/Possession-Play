using UnityEngine;

public class InputController : MonoBehaviour
{
    private Camera _camera;
    private GameController _gameController;

    public void Initialize(Camera camera, GameController gameController)
    {
        _camera = camera;
        _gameController = gameController;
    }

    public void Update()
    {
        Tick();
    }

    public void Tick()
    {
        if (Input.GetMouseButtonDown(0))
        {
            HandlePointer(Input.mousePosition);
        }

        // Touch support
        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            HandlePointer(Input.GetTouch(0).position);
        }
    }

    private void HandlePointer(Vector2 screenPosition)
    {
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
}
