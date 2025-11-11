using UnityEngine;
using UnityEngine.Assertions;
using Zenject;

public class PlayerController : MonoBehaviour
{
    enum InputType
    {
        Start,
        Move,
        Cancel,
        End
    };

    [Inject] Camera mainCamera;
    [Inject] TilemapView tilemapView;
    [Inject] TilemapConfig tilemapViewConfig;

    Vector2Int? selectedTileStack = null;
    /// <summary>
    /// Plane in which we will be moving our selected tile
    /// </summary>
    Plane selectedTilePlane;

    void Update()
    {
        Vector2? inputPosition = null;
        InputType inputType = InputType.Start;

        if (Input.touchCount > 0)
        {
            var result = HandleTouchInput();
            inputPosition = result.position;
            inputType = result.inputType;
        }
        else if (Input.GetMouseButton(0) ||
            Input.GetMouseButtonUp(0))
        {
            var result = HandleMouseInput();
            inputPosition = result.position;
            inputType = result.inputType;
        }

        if (!inputPosition.HasValue) return;

        switch (inputType)
        {
            case InputType.Start:
                TrySelectTileStack(inputPosition.Value);
                break;
            case InputType.Move:
                MoveSelectedTileStack(inputPosition.Value);
                break;
            case InputType.Cancel:
                UnselectTileStack();
                break;
            case InputType.End:
                PerformSelectedMove();
                break;
        }
    }

    private void MoveSelectedTileStack(Vector2 screenTouchPos)
    {
        if (!selectedTileStack.HasValue) return;

        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (!selectedTilePlane.Raycast(ray, out float distance)) return;
        
        Vector3 newWorldTilePoint = ray.GetPoint(distance);

        tilemapView.MoveSelectedTileStack(
            new(newWorldTilePoint.x, newWorldTilePoint.z));
    }

    private void TrySelectTileStack(Vector2 screenTouchPos)
    {
        if (selectedTileStack.HasValue)
            UnselectTileStack();

        RaycastHit hit;

        if (
            Physics.Raycast(
                mainCamera.ScreenPointToRay(screenTouchPos), 
                out hit)
            )
        {
            GameObject touchedObject = hit.collider.gameObject;
            var tile = touchedObject.transform.parent.GetComponent<TileElement>();
            if (tile == null) return;
            Vector2Int tilePos = new Vector2Int(
                    tile.TilePosition.x,
                    tile.TilePosition.y);
            if (!tilemapView.TileStackSelectable(tilePos)) return;

            Vector3 selectedPos = hit.point;
            selectedPos.y += tilemapViewConfig.SelectedTileHeightOffset;
            selectedTilePlane = new(
                inNormal: tile.transform.rotation * Vector3.up,
                inPoint: selectedPos);

            _ = tilemapView.SelectTileStack(tilePos, selectedPos);
            selectedTileStack = tilePos;
        }
    }

    private void UnselectTileStack()
    {
        if (!selectedTileStack.HasValue) return;

        tilemapView.UnselectTileStack();
        selectedTileStack = null;
    }

    private void PerformSelectedMove() =>
        _ = tilemapView.PerformSelectedMove();

    private (Vector2 position, InputType inputType) 
        HandleTouchInput()
    {
        Assert.IsTrue(Input.touchCount > 0);

        (Vector2 position, InputType inputType) result = new();

        Touch touch = Input.GetTouch(0);

        result.position = touch.position;
        switch (touch.phase)
        {
            case TouchPhase.Began:
                result.inputType = InputType.Start;
                break;
            case TouchPhase.Moved:
            case TouchPhase.Stationary:
                result.inputType = InputType.Move;
                break;
            case TouchPhase.Canceled:
                result.inputType = InputType.Cancel;
                break;
            case TouchPhase.Ended:
                result.inputType = InputType.End;
                break;
        }
        
        return result;
    }

    private (Vector2 position, InputType inputType)
        HandleMouseInput()
    {
        Assert.IsTrue(
            Input.GetMouseButton(0) || 
            Input.GetMouseButtonUp(0));

        (Vector2 position, InputType inputType) result = new();

        result.position = Input.mousePosition;
        if (Input.GetMouseButtonDown(0))
            result.inputType = InputType.Start;
        else if (Input.GetMouseButtonUp(0))
            result.inputType = InputType.End;
        else if (Input.GetMouseButton(0))
            result.inputType = InputType.Move;

        return result;
    }
}
