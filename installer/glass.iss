// The look of Setup and Uninstall: the app's painted glass (Shell\Theme.cs) in light and dark, like Windows. Only paint lives
// here. Every control stays Inno Setup's own, so keyboard, screen readers and the steps of installing are untouched, and with
// a high-contrast theme, /NOSTYLE or a failure nothing is painted at all.
type
  TGlassRect = record Left, Top, Right, Bottom: Integer; end;
  TGlassPoint = record X, Y: Integer; end;
  TGlassTrack = record Size, Flags: DWORD; Wnd: HWND; Time: DWORD; end;
  TGlassParagraph = record Size, Mask: DWORD; Number, Effects: Word; Start, Right, Offset: LongInt; Align, Tabs: Word; Stops: array[0..31] of LongInt; end;
  TGlassLetters = record Size, Mask, Effects: DWORD; Height, Offset: LongInt; Colour: DWORD; More: array[0..16] of LongInt; end;
  TGlassStart = record Version, Callback, NoThread, NoCodecs: DWORD; end;

const
  gKey = 1; gQuiet = 2; gRadio = 3; gBar = 4; gList = 5; gForm = 6;
  gText = 8; gMuted = 9; gAccent = 10; gDanger = 11;
  gCentre = 32; gPath = 64; // added to a text's kind
  gFace = 'Alexandria SemiBold';

function GetDC(Wnd: HWND): THandle; external 'GetDC@user32.dll stdcall';
function ReleaseDC(Wnd: HWND; Dc: THandle): Integer; external 'ReleaseDC@user32.dll stdcall';
function CreateCompatibleDC(Dc: THandle): THandle; external 'CreateCompatibleDC@gdi32.dll stdcall';
function CreateCompatibleBitmap(Dc: THandle; W, H: Integer): THandle; external 'CreateCompatibleBitmap@gdi32.dll stdcall';
function SelectObject(Dc, Obj: THandle): THandle; external 'SelectObject@gdi32.dll stdcall';
function DeleteObject(Obj: THandle): BOOL; external 'DeleteObject@gdi32.dll stdcall';
function DeleteDC(Dc: THandle): BOOL; external 'DeleteDC@gdi32.dll stdcall';
function BitBlt(Dc: THandle; X, Y, W, H: Integer; Source: THandle; SX, SY: Integer; Rop: DWORD): BOOL; external 'BitBlt@gdi32.dll stdcall';
function SetBkMode(Dc: THandle; Mode: Integer): Integer; external 'SetBkMode@gdi32.dll stdcall';
function SetTextColor(Dc: THandle; Colour: DWORD): DWORD; external 'SetTextColor@gdi32.dll stdcall';
function DrawText(Dc: THandle; Text: String; Count: Integer; var R: TGlassRect; Format: UINT): Integer; external 'DrawTextW@user32.dll stdcall';
function GetClientRect(Wnd: HWND; var R: TGlassRect): BOOL; external 'GetClientRect@user32.dll stdcall';
function MapWindowPoints(From, Into: HWND; var P: TGlassPoint; Count: UINT): Integer; external 'MapWindowPoints@user32.dll stdcall';
function GetAncestor(Wnd: HWND; Flags: UINT): HWND; external 'GetAncestor@user32.dll stdcall';
function GetFocus(): HWND; external 'GetFocus@user32.dll stdcall';
function IsWindowEnabled(Wnd: HWND): BOOL; external 'IsWindowEnabled@user32.dll stdcall';
function GetWindowLong(Wnd: HWND; Index: Integer): LongInt; external 'GetWindowLongW@user32.dll stdcall';
function GetWindowText(Wnd: HWND; Text: String; Max: Integer): Integer; external 'GetWindowTextW@user32.dll stdcall';
function InvalidateRect(Wnd: HWND; R: LongInt; Erase: BOOL): BOOL; external 'InvalidateRect@user32.dll stdcall';
function ValidateRect(Wnd: HWND; R: LongInt): BOOL; external 'ValidateRect@user32.dll stdcall';
function TrackMouseEvent(var Track: TGlassTrack): BOOL; external 'TrackMouseEvent@user32.dll stdcall';
function GetTickCount(): DWORD; external 'GetTickCount@kernel32.dll stdcall';
function ListItemRect(Wnd: HWND; Msg: UINT; Index: LongInt; var R: TGlassRect): LongInt; external 'SendMessageW@user32.dll stdcall';
function SetLetters(Wnd: HWND; Msg: UINT; WParam: LongInt; var Look: TGlassLetters): LongInt; external 'SendMessageW@user32.dll stdcall';
function SetParagraph(Wnd: HWND; Msg: UINT; WParam: LongInt; var Form: TGlassParagraph): LongInt; external 'SendMessageW@user32.dll stdcall';
function SetWindowSubclass(Wnd: HWND; Proc, Id, Kind: LongWord): BOOL; external 'SetWindowSubclass@comctl32.dll stdcall';
function RemoveWindowSubclass(Wnd: HWND; Proc, Id: LongWord): BOOL; external 'RemoveWindowSubclass@comctl32.dll stdcall';
function SetWindowsHookEx(Id: Integer; Proc: LongWord; Module: THandle; Thread: DWORD): THandle; external 'SetWindowsHookExW@user32.dll stdcall';
function UnhookWindowsHookEx(Hook: THandle): BOOL; external 'UnhookWindowsHookEx@user32.dll stdcall';
function CallNextHookEx(Hook: THandle; Code: Integer; WParam, LParam: LongInt): LongInt; external 'CallNextHookEx@user32.dll stdcall';
function GetCurrentThreadId(): DWORD; external 'GetCurrentThreadId@kernel32.dll stdcall';
function EnumChildWindows(Wnd: HWND; Callback: LongWord; Param: LongInt): BOOL; external 'EnumChildWindows@user32.dll stdcall';
function GetClassName(Wnd: HWND; Text: String; Max: Integer): Integer; external 'GetClassNameW@user32.dll stdcall';
function DefSubclassProc(Wnd: HWND; Msg: UINT; WParam, LParam: LongInt): LongInt; external 'DefSubclassProc@comctl32.dll stdcall';
function DwmSetWindowAttribute(Wnd: HWND; Attribute: DWORD; var Value: DWORD; Size: DWORD): LongInt; external 'DwmSetWindowAttribute@dwmapi.dll stdcall delayload';

function GdiplusStartup(var Token: DWORD; var Input: TGlassStart; Output: DWORD): Integer; external 'GdiplusStartup@gdiplus.dll stdcall';
function GdipCreateFromHDC(Dc: THandle; var G: DWORD): Integer; external 'GdipCreateFromHDC@gdiplus.dll stdcall';
function GdipDeleteGraphics(G: DWORD): Integer; external 'GdipDeleteGraphics@gdiplus.dll stdcall';
function GdipSetSmoothingMode(G: DWORD; Mode: Integer): Integer; external 'GdipSetSmoothingMode@gdiplus.dll stdcall';
function GdipSetInterpolationMode(G: DWORD; Mode: Integer): Integer; external 'GdipSetInterpolationMode@gdiplus.dll stdcall';
function GdipSetPixelOffsetMode(G: DWORD; Mode: Integer): Integer; external 'GdipSetPixelOffsetMode@gdiplus.dll stdcall';
function GdipCreatePath(Mode: Integer; var Path: DWORD): Integer; external 'GdipCreatePath@gdiplus.dll stdcall';
function GdipDeletePath(Path: DWORD): Integer; external 'GdipDeletePath@gdiplus.dll stdcall';
function GdipAddPathArcI(Path: DWORD; X, Y, W, H: Integer; Start, Sweep: Single): Integer; external 'GdipAddPathArcI@gdiplus.dll stdcall';
function GdipAddPathEllipseI(Path: DWORD; X, Y, W, H: Integer): Integer; external 'GdipAddPathEllipseI@gdiplus.dll stdcall';
function GdipClosePathFigure(Path: DWORD): Integer; external 'GdipClosePathFigure@gdiplus.dll stdcall';
function GdipCreateLineBrushFromRectI(var R: TGlassRect; Top, Foot: DWORD; Mode, Wrap: Integer; var Brush: DWORD): Integer; external 'GdipCreateLineBrushFromRectI@gdiplus.dll stdcall';
function GdipCreatePathGradientFromPath(Path: DWORD; var Brush: DWORD): Integer; external 'GdipCreatePathGradientFromPath@gdiplus.dll stdcall';
function GdipSetPathGradientCenterColor(Brush, Colour: DWORD): Integer; external 'GdipSetPathGradientCenterColor@gdiplus.dll stdcall';
function GdipSetPathGradientSurroundColorsWithCount(Brush: DWORD; var Colour: DWORD; var Count: Integer): Integer; external 'GdipSetPathGradientSurroundColorsWithCount@gdiplus.dll stdcall';
function GdipDeleteBrush(Brush: DWORD): Integer; external 'GdipDeleteBrush@gdiplus.dll stdcall';
function GdipFillPath(G, Brush, Path: DWORD): Integer; external 'GdipFillPath@gdiplus.dll stdcall';
function GdipFillRectangleI(G, Brush: DWORD; X, Y, W, H: Integer): Integer; external 'GdipFillRectangleI@gdiplus.dll stdcall';
function GdipCreatePen1(Colour: DWORD; Width: Single; Units: Integer; var Pen: DWORD): Integer; external 'GdipCreatePen1@gdiplus.dll stdcall';
function GdipCreatePen2(Brush: DWORD; Width: Single; Units: Integer; var Pen: DWORD): Integer; external 'GdipCreatePen2@gdiplus.dll stdcall';
function GdipSetPenLineCap(Pen: DWORD; Start, Finish, Dash: Integer): Integer; external 'GdipSetPenLineCap197819@gdiplus.dll stdcall';
function GdipDeletePen(Pen: DWORD): Integer; external 'GdipDeletePen@gdiplus.dll stdcall';
function GdipDrawPath(G, Pen, Path: DWORD): Integer; external 'GdipDrawPath@gdiplus.dll stdcall';
function GdipDrawLineI(G, Pen: DWORD; X1, Y1, X2, Y2: Integer): Integer; external 'GdipDrawLineI@gdiplus.dll stdcall';
function GdipLoadImageFromFile(Name: String; var Image: DWORD): Integer; external 'GdipLoadImageFromFile@gdiplus.dll stdcall';
function GdipDrawImageRectI(G, Image: DWORD; X, Y, W, H: Integer): Integer; external 'GdipDrawImageRectI@gdiplus.dll stdcall';
function GdipDisposeImage(Image: DWORD): Integer; external 'GdipDisposeImage@gdiplus.dll stdcall';

var
  Glass, Night, Mirror: Boolean;     // painted at all; dark; right to left
  GlassCall, ButtonCall: LongWord;
  GlassHooked: THandle;
  GlassPicture: String;              // the app's icon as a picture
  Hot: HWND;                         // the control under the pointer
  Backs: array[0..3] of TBitmap;     // what lies behind the controls of each open window
  BackOf: array[0..3] of HWND;
  Painted: array of HWND;
  Percent: TNewStaticText;

// 'light|dark' as AARRGGBB, the way Theme.cs writes them
function Tone(const Pair: String): DWORD;
var
  S: String;
begin
  if Night then S := Copy(Pair, 10, 8) else S := Copy(Pair, 1, 8);
  Result := (DWORD(StrToInt('$' + Copy(S, 1, 4))) shl 16) or DWORD(StrToInt('$' + Copy(S, 5, 4)));
end;

function Plain(Colour: DWORD): TColor; // for GDI: no alpha, BBGGRR
begin
  Result := ((Colour and $FF) shl 16) or (Colour and $FF00) or ((Colour shr 16) and $FF);
end;

function TextTone(Kind: Integer): TColor;
begin
  case Kind of
    gMuted: Result := Plain(Tone('FF415558|FFB6C5C8'));
    gAccent: Result := Plain(Tone('FF146E78|FF6ED0D9'));
    gDanger: Result := Plain(Tone('FFA5331E|FFFFAA94'));
  else
    Result := Plain(Tone('FF0D2327|FFEDF4F4'));
  end;
end;

function RoundPath(X, Y, W, H, R: Integer): DWORD;
var
  D: Integer;
begin
  D := R * 2;
  if D > H then D := H;
  if D > W then D := W;
  GdipCreatePath(0, Result);
  GdipAddPathArcI(Result, X, Y, D, D, 180, 90);
  GdipAddPathArcI(Result, X + W - D, Y, D, D, 270, 90);
  GdipAddPathArcI(Result, X + W - D, Y + H - D, D, D, 0, 90);
  GdipAddPathArcI(Result, X, Y + H - D, D, D, 90, 90);
  GdipClosePathFigure(Result);
end;

function Fade(Y, H: Integer; Top, Foot: DWORD): DWORD; // a brush from Top down to Foot
var
  R: TGlassRect;
begin
  R.Left := 0; R.Top := Y - 1; R.Right := 16; R.Bottom := H + 2; // x, y, width, height
  GdipCreateLineBrushFromRectI(R, Top, Foot, 1, 0, Result);
end;

// one piece of glass: filled from Top to Foot, with an edge of one pixel that is lighter above
procedure Pane(G: DWORD; X, Y, W, H, R: Integer; Top, Foot, RimTop, RimFoot: DWORD);
var
  Path, Brush, Pen: DWORD;
begin
  Path := RoundPath(X, Y, W - 1, H - 1, R);
  Brush := Fade(Y, H, Top, Foot);
  GdipFillPath(G, Brush, Path);
  GdipDeleteBrush(Brush);
  Brush := Fade(Y, H, RimTop, RimFoot);
  GdipCreatePen2(Brush, 1, 2, Pen);
  GdipDrawPath(G, Pen, Path);
  GdipDeletePen(Pen);
  GdipDeleteBrush(Brush);
  GdipDeletePath(Path);
end;

procedure Ring(G: DWORD; X, Y, W, H, R: Integer; Colour: DWORD);
var
  Path, Pen: DWORD;
begin
  Path := RoundPath(X, Y, W - 1, H - 1, R);
  GdipCreatePen1(Colour, ScaleY(2), 2, Pen);
  GdipDrawPath(G, Pen, Path);
  GdipDeletePen(Pen);
  GdipDeletePath(Path);
end;

procedure Glow(G: DWORD; X, Y, W, H: Integer; Colour: DWORD);
var
  Path, Brush, None: DWORD;
  Count: Integer;
begin
  GdipCreatePath(0, Path);
  GdipAddPathEllipseI(Path, X - W, Y - H, W * 2, H * 2);
  GdipCreatePathGradientFromPath(Path, Brush);
  GdipSetPathGradientCenterColor(Brush, Colour);
  None := Colour and $FFFFFF;
  Count := 1;
  GdipSetPathGradientSurroundColorsWithCount(Brush, None, Count);
  GdipFillPath(G, Brush, Path);
  GdipDeleteBrush(Brush);
  GdipDeletePath(Path);
end;

procedure Tick(G: DWORD; X, Y, Size: Integer; Colour: DWORD); // in a square of Size at X, Y
var
  Pen: DWORD;
begin
  GdipCreatePen1(Colour, Size / 9.0, 2, Pen);
  GdipSetPenLineCap(Pen, 2, 2, 2);
  GdipDrawLineI(G, Pen, X + Size * 28 div 100, Y + Size * 52 div 100, X + Size * 44 div 100, Y + Size * 67 div 100);
  GdipDrawLineI(G, Pen, X + Size * 44 div 100, Y + Size * 67 div 100, X + Size * 73 div 100, Y + Size * 35 div 100);
  GdipDeletePen(Pen);
end;

function NewGraphics(Dc: THandle): DWORD;
begin
  GdipCreateFromHDC(Dc, Result);
  GdipSetSmoothingMode(Result, 4);
  GdipSetInterpolationMode(Result, 7);
end;

// The ground of a window: petrol with two soft lights, as in the app
function Ground(W, H: Integer; var G: DWORD): TBitmap;
var
  Brush: DWORD;
begin
  Result := TBitmap.Create;
  Result.Width := W;
  Result.Height := H;
  G := NewGraphics(Result.Canvas.Handle);
  Brush := Fade(0, H, Tone('FFEEF5F6|FF1A272C'), Tone('FFDCE8EA|FF0A1114'));
  GdipFillRectangleI(G, Brush, 0, 0, W, H);
  GdipDeleteBrush(Brush);
  Glow(G, W * 88 div 100, 0, W * 75 div 100, H * 60 div 100, Tone('387CCBD3|2E3A9AA6'));
  Glow(G, W * 6 div 100, H, W * 80 div 100, H * 70 div 100, Tone('2E4FB3BD|331F7A86'));
end;

procedure Panel(G: DWORD; X, Y, W, H: Integer);
begin
  Pane(G, X, Y, W, H, ScaleY(16), Tone('CCFFFFFF|15DCF3F5'), Tone('8FFFFFFF|0BDCF3F5'), Tone('FFFFFFFF|57E6FBFC'), Tone('2E1D5660|17E6FBFC'));
end;

procedure Field(G: DWORD; X, Y, W, H: Integer); // behind a text box, whose own colour is the same
begin
  Pane(G, X, Y, W, H, ScaleY(12), Tone('FFFBFDFD|FF1E2B2F'), Tone('FFFBFDFD|FF1E2B2F'), Tone('66415558|33E6FBFC'), Tone('66415558|33E6FBFC'));
end;

procedure Picture(G: DWORD; X, Y, Size: Integer);
var
  Image: DWORD;
begin
  if GdipLoadImageFromFile(GlassPicture, Image) <> 0 then Exit;
  GdipDrawImageRectI(G, Image, X, Y, Size, Size);
  GdipDisposeImage(Image);
end;

procedure SetBack(Wnd: HWND; Back: TBitmap); // nil: the window is gone
var
  I, Free: Integer;
begin
  Free := -1;
  for I := 3 downto 0 do
    if BackOf[I] = Wnd then begin Free := I; Break; end
    else if BackOf[I] = 0 then Free := I;
  if Free < 0 then Exit;
  if Backs[Free] <> nil then Backs[Free].Free;
  Backs[Free] := Back;
  if Back = nil then BackOf[Free] := 0 else BackOf[Free] := Wnd;
end;

function HasBack(Wnd: HWND): Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 0 to 3 do
    if BackOf[I] = Wnd then Result := True;
end;

function TextOf(Wnd: HWND): String;
var
  Count: Integer;
begin
  SetLength(Result, 1024);
  Count := GetWindowText(Wnd, Result, 1024);
  SetLength(Result, Count);
end;

function ClassOf(Wnd: HWND): String;
var
  Count: Integer;
begin
  SetLength(Result, 128);
  Count := GetClassName(Wnd, Result, 128);
  SetLength(Result, Count);
end;

procedure PutText(Dc: THandle; const Text: String; X, Y, W, H: Integer; Colour: TColor; Format: UINT);
var
  R: TGlassRect;
begin
  R.Left := X; R.Top := Y; R.Right := X + W; R.Bottom := Y + H;
  SetTextColor(Dc, Colour);
  if Mirror and (Format and $800 = 0) then Format := Format or $20000; // DT_RTLREADING, not for a path
  if Mirror and (Format and 1 = 0) then Format := Format or 2; // DT_RIGHT
  DrawText(Dc, Text, Length(Text), R, Format);
end;

procedure PaintKey(Wnd: HWND; Dc: THandle; G: DWORD; W, H, Kind: Integer; Cues: LongInt);
var
  State: LongInt;
  Colour: TColor;
  Format: UINT;
begin
  State := SendMessage(Wnd, $F2, 0, 0); // BM_GETSTATE
  if not IsWindowEnabled(Wnd) then
  begin
    Pane(G, 0, 0, W, H, H, Tone('0C0C4049|0EDCF3F5'), Tone('120C4049|0ADCF3F5'), Tone('140C4049|14E6FBFC'), Tone('140C4049|14E6FBFC'));
    Colour := Plain(Tone('FF6B8084|FF7E9195'));
  end
  else if Kind = gKey then
  begin
    if (State and 4 = 0) and (Hot = Wnd) then Pane(G, 0, 0, W, H, H, Tone('FF197F8A|FF1B818B'), Tone('FF136873|FF166F79'), Tone('80FFFFFF|8CC9F8FB'), Tone('1AFFFFFF|26C9F8FB'))
    else if State and 4 <> 0 then Pane(G, 0, 0, W, H, H, Tone('FF0E535D|FF0F5862'), Tone('FF0C4049|FF0E434C'), Tone('1AFFFFFF|26C9F8FB'), Tone('1AFFFFFF|26C9F8FB'))
    else Pane(G, 0, 0, W, H, H, Tone('FF177A84|FF1A7F89'), Tone('FF0E535D|FF0F5862'), Tone('80FFFFFF|8CC9F8FB'), Tone('1AFFFFFF|26C9F8FB'));
    Colour := $FFFFFF;
  end
  else
  begin
    if (State and 4 <> 0) or (Hot = Wnd) then Pane(G, 0, 0, W, H, H, Tone('200C4049|2EDCF3F5'), Tone('2B0C4049|1FDCF3F5'), Tone('B3FFFFFF|4DE6FBFC'), Tone('2E0C4049|14E6FBFC'))
    else Pane(G, 0, 0, W, H, H, Tone('120C4049|1CDCF3F5'), Tone('1C0C4049|12DCF3F5'), Tone('B3FFFFFF|4DE6FBFC'), Tone('2E0C4049|14E6FBFC'));
    Colour := TextTone(gText);
  end;
  if (GetFocus() = Wnd) and (Cues and 1 = 0) then
    if Kind = gKey then Ring(G, ScaleY(3), ScaleY(3), W - ScaleY(6), H - ScaleY(6), H, $CCFFFFFF)
    else Ring(G, ScaleY(1), ScaleY(1), W - ScaleY(2), H - ScaleY(2), H, Tone('FF146E78|FF6ED0D9'));
  Format := $25; // centre, middle, one line
  if Cues and 2 <> 0 then Format := Format or $100000; // DT_HIDEPREFIX
  PutText(Dc, TextOf(Wnd), 0, 0, W, H, Colour, Format);
end;

// a radio button or a check box with its words, across W
procedure PaintChoice(Wnd: HWND; Dc: THandle; G: DWORD; const Text: String; Y, W, H: Integer; Round, Checked, Focus: Boolean; Cues: LongInt);
var
  X, Size, R: Integer;
  Format: UINT;
begin
  Size := ScaleY(18);
  if Mirror then X := W - Size - ScaleX(5) else X := ScaleX(5);
  if Round then R := Size else R := ScaleY(6);
  if Checked then
  begin
    Pane(G, X, Y + (H - Size) div 2, Size, Size, R, Tone('FF177A84|FF1A7F89'), Tone('FF0E535D|FF0F5862'), Tone('80FFFFFF|8CC9F8FB'), Tone('1AFFFFFF|26C9F8FB'));
    if Round then Pane(G, X + Size * 32 div 100, Y + (H - Size) div 2 + Size * 32 div 100, Size * 40 div 100, Size * 40 div 100, Size, $FFFFFFFF, $FFFFFFFF, $FFFFFFFF, $FFFFFFFF)
    else Tick(G, X, Y + (H - Size) div 2, Size, $FFFFFFFF);
  end
  else if Hot = Wnd then Pane(G, X, Y + (H - Size) div 2, Size, Size, R, Tone('FFFFFFFF|2EDCF3F5'), Tone('FFFFFFFF|2EDCF3F5'), Tone('FF146E78|FF6ED0D9'), Tone('FF146E78|FF6ED0D9'))
  else Pane(G, X, Y + (H - Size) div 2, Size, Size, R, Tone('FFFFFFFF|1ADCF3F5'), Tone('FFFFFFFF|1ADCF3F5'), Tone('FF6B8084|FF8FA3A7'), Tone('FF6B8084|FF8FA3A7'));
  if Focus and (Cues and 1 = 0) then Ring(G, X - ScaleY(4), Y + (H - Size) div 2 - ScaleY(4), Size + ScaleY(8), Size + ScaleY(8), R + ScaleY(4), Tone('FF146E78|FF6ED0D9'));
  Format := $24;
  if Cues and 2 <> 0 then Format := Format or $100000;
  if Mirror then X := 0 else X := Size + ScaleX(16);
  PutText(Dc, Text, X, Y, W - Size - ScaleX(16), H, TextTone(gText), Format);
end;

procedure PaintList(Wnd: HWND; Dc: THandle; G: DWORD; W: Integer; Cues: LongInt);
var
  List: TNewCheckListBox;
  R: TGlassRect;
  I: Integer;
begin
  List := WizardForm.TasksList;
  if List.Handle <> Wnd then List := WizardForm.RunList;
  for I := 0 to List.Items.Count - 1 do
  begin
    if ListItemRect(Wnd, $198, I, R) = -1 then Continue; // LB_GETITEMRECT
    if (List = WizardForm.TasksList) and (I = 0) then PutText(Dc, List.ItemCaption[I], 0, R.Top, W, R.Bottom - R.Top, TextTone(gMuted), $24)
    else PaintChoice(Wnd, Dc, G, List.ItemCaption[I], R.Top, W, R.Bottom - R.Top, False, List.Checked[I], (GetFocus() = Wnd) and (List.ItemIndex = I), Cues);
  end;
end;

procedure PaintBar(Wnd: HWND; G: DWORD; W, H: Integer);
var
  Low, High, X, Part: Integer;
  Top, Foot: DWORD;
begin
  Pane(G, 0, 0, W, H, H, Tone('1C0C4049|1ADCF3F5'), Tone('120C4049|10DCF3F5'), Tone('240C4049|14E6FBFC'), Tone('B3FFFFFF|33E6FBFC'));
  if SendMessage(Wnd, $411, 0, 0) = 2 then begin Top := Tone('FFC8482F|FFFFAA94'); Foot := Tone('FFA5331E|FFE0735A'); end // PBM_GETSTATE: an error
  else begin Top := Tone('FF1F919D|FF6ED0D9'); Foot := Tone('FF146E78|FF2F9AA5'); end;
  if GetWindowLong(Wnd, -16) and 8 <> 0 then // PBS_MARQUEE: how long it takes is not known
  begin
    Part := W div 4;
    X := Integer(GetTickCount() mod 1600) * (W - Part) div 800;
    if X > W - Part then X := 2 * (W - Part) - X;
  end
  else
  begin
    Low := SendMessage(Wnd, $407, 1, 0);
    High := SendMessage(Wnd, $407, 0, 0);
    if High <= Low then Exit;
    Part := Round((SendMessage(Wnd, $408, 0, 0) - Low) * 1.0 * W / (High - Low));
    if Part <= 0 then Exit;
    if Part < H then Part := H;
    if Mirror then X := W - Part else X := 0;
  end;
  Pane(G, X, 0, Part, H, H, Top, Foot, Tone('99FFFFFF|B3E6FBFC'), Tone('1AFFFFFF|26C9F8FB'));
end;

procedure PaintControl(Wnd: HWND; Kind: Integer; Target: THandle);
var
  R: TGlassRect;
  P: TGlassPoint;
  Dc, Sheet, OldSheet, OldFont: THandle;
  Root: HWND;
  G: DWORD;
  Format: UINT;
  Cues: LongInt;
  I: Integer;
begin
  GetClientRect(Wnd, R);
  if (R.Right <= 0) or (R.Bottom <= 0) then Exit;
  Root := GetAncestor(Wnd, 2);
  MapWindowPoints(Wnd, Root, P, 1);
  Dc := CreateCompatibleDC(Target);
  Sheet := CreateCompatibleBitmap(Target, R.Right, R.Bottom);
  OldSheet := SelectObject(Dc, Sheet);
  for I := 0 to 3 do
    if (BackOf[I] = Root) and (Root <> 0) then BitBlt(Dc, 0, 0, R.Right, R.Bottom, Backs[I].Canvas.Handle, P.X, P.Y, $CC0020);
  if Kind <> gForm then
  begin
    OldFont := SelectObject(Dc, SendMessage(Wnd, $31, 0, 0)); // WM_GETFONT
    SetBkMode(Dc, 1);
    Cues := SendMessage(Wnd, $129, 0, 0); // WM_QUERYUISTATE: 1 no focus ring, 2 no underlined letters, until a key is used
    G := NewGraphics(Dc);
    case Kind of
      gKey, gQuiet: PaintKey(Wnd, Dc, G, R.Right, R.Bottom, Kind, Cues);
      gRadio: PaintChoice(Wnd, Dc, G, TextOf(Wnd), 0, R.Right, R.Bottom, True, SendMessage(Wnd, $F0, 0, 0) = 1, GetFocus() = Wnd, Cues);
      gBar: PaintBar(Wnd, G, R.Right, R.Bottom);
      gList: PaintList(Wnd, Dc, G, R.Right, Cues);
    else begin
      Format := $10; // words wrap
      if Kind and gCentre <> 0 then Format := Format or 1;
      if Kind and gPath <> 0 then Format := $20 or $800 or $4000 else Format := Format or $100000; // one line, '&' as it is, shortened in the middle
      PutText(Dc, TextOf(Wnd), 0, 0, R.Right, R.Bottom, TextTone(Kind and 15), Format);
    end; end;
    GdipDeleteGraphics(G);
    SelectObject(Dc, OldFont);
  end;
  BitBlt(Target, 0, 0, R.Right, R.Bottom, Dc, 0, 0, $CC0020);
  SelectObject(Dc, OldSheet);
  DeleteObject(Sheet);
  DeleteDC(Dc);
end;

function GlassProc(Wnd: HWND; Msg: UINT; WParam, LParam: LongInt; Id, Kind: LongWord): LongInt;
var
  Dc: THandle;
  Track: TGlassTrack;
  Quiet: Boolean;
begin
  Result := 0;
  if Kind = gForm then
  begin
    if Msg = $14 then begin PaintControl(Wnd, Kind, WParam); Result := 1; Exit; end; // WM_ERASEBKGND
    if Msg = $82 then begin RemoveWindowSubclass(Wnd, GlassCall, 1); SetBack(Wnd, nil); end; // WM_NCDESTROY
    Result := DefSubclassProc(Wnd, Msg, WParam, LParam);
    Exit;
  end;
  case Msg of
    $0F: // WM_PAINT
      begin
        ValidateRect(Wnd, 0);
        Dc := GetDC(Wnd);
        PaintControl(Wnd, Kind, Dc);
        ReleaseDC(Wnd, Dc);
        Exit;
      end;
    $14: begin Result := 1; Exit; end;
    $BC2B: begin InvalidateRect(Wnd, 0, False); Result := 1; Exit; end; // a list wants to draw one item itself
    $82: RemoveWindowSubclass(Wnd, GlassCall, 1);
    $200: // WM_MOUSEMOVE
      if (Hot <> Wnd) and (Kind <= gRadio) then
      begin
        Hot := Wnd;
        Track.Size := 16; Track.Flags := 2; Track.Wnd := Wnd; Track.Time := 0;
        TrackMouseEvent(Track);
        InvalidateRect(Wnd, 0, False);
      end;
    $2A3: if Hot = Wnd then begin Hot := 0; InvalidateRect(Wnd, 0, False); end; // WM_MOUSELEAVE
  end;
  // Windows draws a new text or a pressed key at once, in its own way: not while it is told to wait
  Quiet := ((Msg = $0C) or (Msg = $F1) or (Msg = $F3)) and (GetWindowLong(Wnd, -16) and $10000000 <> 0); // WS_VISIBLE
  if Quiet then DefSubclassProc(Wnd, $0B, 0, 0); // WM_SETREDRAW
  Result := DefSubclassProc(Wnd, Msg, WParam, LParam);
  if Quiet then DefSubclassProc(Wnd, $0B, 1, 0);
  case Msg of // what changes how a control looks
    $07, $08, $0A, $0C, $F1, $F3, $F4, $113, $128, $402, $406, $40A, $410, $100, $101, $201, $202: InvalidateRect(Wnd, 0, False);
  end;
end;

procedure Paint(Wnd: HWND; Kind: Integer);
var
  I: Integer;
begin
  SetWindowSubclass(Wnd, GlassCall, 1, Kind);
  for I := 0 to GetArrayLength(Painted) - 1 do
    if Painted[I] = Wnd then Exit;
  SetArrayLength(Painted, GetArrayLength(Painted) + 1);
  Painted[GetArrayLength(Painted) - 1] := Wnd;
end;

procedure Dress(Control: TWinControl; Kind: Integer);
begin
  if not Glass then Exit;
  Paint(Control.Handle, Kind);
  InvalidateRect(Control.Handle, 0, False);
end;

procedure DressTitle(Wnd: HWND); // the title bar in the colour of the ground; Windows 10 leaves its own
var
  Value: DWORD;
begin
  try
    Value := Ord(Night);
    DwmSetWindowAttribute(Wnd, 20, Value, 4);
    Value := Plain(Tone('FFEEF5F6|FF1A272C'));
    DwmSetWindowAttribute(Wnd, 35, Value, 4);
    Value := TextTone(gText);
    DwmSetWindowAttribute(Wnd, 36, Value, 4);
  except
  end;
end;

function DressButton(Wnd: HWND; Param: LongInt): BOOL;
begin
  Result := True;
  if Pos('Button', ClassOf(Wnd)) = 0 then Exit;
  if GetWindowLong(Wnd, -16) and 15 = 1 then Paint(Wnd, gKey) // the button Enter presses
  else Paint(Wnd, gQuiet);
end;

// Inno Setup's own message boxes and its list of folders, just before they are shown: asked of Windows for this thread alone
function GlassHook(Code: Integer; WParam, LParam: LongInt): LongInt;
var
  R: TGlassRect;
  G, Brush: DWORD;
  Back: TBitmap;
  Name: String;
begin
  Name := '';
  if Code = 5 then Name := ClassOf(WParam); // HCBT_ACTIVATE
  if ((Name = 'TTaskDialogForm') or (Name = 'TSelectFolderForm')) and not HasBack(WParam) then
  begin
    GetClientRect(WParam, R);
    Back := TBitmap.Create;
    Back.Width := R.Right;
    Back.Height := R.Bottom;
    G := NewGraphics(Back.Canvas.Handle);
    Brush := Fade(0, R.Bottom, Tone('FFE5EFF1|FF12191D'), Tone('FFE5EFF1|FF12191D')); // WizardBackColor
    GdipFillRectangleI(G, Brush, 0, 0, R.Right, R.Bottom);
    GdipDeleteBrush(Brush);
    GdipDeleteGraphics(G);
    SetBack(WParam, Back);
    Paint(WParam, gForm);
    EnumChildWindows(WParam, ButtonCall, 0);
    DressTitle(WParam);
  end;
  Result := CallNextHookEx(0, Code, WParam, LParam);
end;

procedure StartGlass(const PictureFile: String);
var
  Token: DWORD;
  Start: TGlassStart;
begin
  if Glass or HighContrastActive or HasParam('/NOSTYLE') then Exit;
  try
    Start.Version := 1;
    if GdiplusStartup(Token, Start, 0) <> 0 then Exit;
    Night := IsDarkInstallMode;
    Mirror := ActiveLanguage = 'arabic';
    GlassPicture := PictureFile;
    GlassCall := CreateCallback(@GlassProc);
    ButtonCall := CreateCallback(@DressButton);
    GlassHooked := SetWindowsHookEx(5, CreateCallback(@GlassHook), 0, GetCurrentThreadId());
    Glass := True;
  except
    Log('ZLM: Setup keeps the plain look: ' + GetExceptionMessage);
  end;
end;

<event('DeinitializeSetup')>
procedure EndGlass(); // Windows must not call the script once it has ended: some windows outlive it
var
  I: Integer;
begin
  Glass := False;
  for I := 0 to GetArrayLength(Painted) - 1 do RemoveWindowSubclass(Painted[I], GlassCall, 1);
  SetArrayLength(Painted, 0);
  if GlassHooked <> 0 then UnhookWindowsHookEx(GlassHooked);
  GlassHooked := 0;
end;

function TextHeight(const Text, Face: String; Size, Width: Integer): Integer; // wrapped to Width
var
  Sheet: TBitmap;
  R: TGlassRect;
begin
  Sheet := TBitmap.Create;
  try
    Sheet.Canvas.Font.Name := Face;
    Sheet.Canvas.Font.Size := Size;
    R.Right := Width;
    DrawText(Sheet.Canvas.Handle, Text, Length(Text), R, $410); // DT_CALCRECT, words wrap
    Result := R.Bottom;
  finally
    Sheet.Free;
  end;
end;

function TextWidth(const Text: String): Integer; // in the size of the pages
var
  Sheet: TBitmap;
begin
  Sheet := TBitmap.Create;
  try
    Sheet.Canvas.Font.Name := WizardForm.Font.Name;
    Sheet.Canvas.Font.Size := WizardForm.Font.Size;
    Result := Sheet.Canvas.TextWidth(Text);
  finally
    Sheet.Free;
  end;
end;

// ---- windows of our own: a question or a notice

// W by H as asked: with a larger scale of Windows CreateCustomForm enlarges a size that ScaleX has enlarged already (6.7.3)
function NewForm(W, H: Integer): TSetupForm;
var
  X, Y: Integer;
begin
  Result := CreateCustomForm(W, H, True, True);
  X := Result.ClientWidth;
  Y := Result.ClientHeight;
  if (X = W) and (Y = H) then Exit;
  Result.Free;
  Result := CreateCustomForm(W * W div X, H * H div Y, True, True);
end;

function NewText(Form: TSetupForm; const Caption, Face: String; Left, Top, Width, Size, Kind: Integer): TNewStaticText;
begin
  Result := TNewStaticText.Create(Form);
  Result.Parent := Form;
  Result.AutoSize := False;
  Result.WordWrap := True;
  Result.ShowAccelChar := False;
  Result.Caption := Caption;
  Result.Font.Name := Face;
  Result.Font.Size := Size;
  if Glass then Result.Font.Color := TextTone(Kind and 15); // else Windows' own: high contrast stays readable
  Result.SetBounds(Left, Top, Width, TextHeight(Caption, Face, Size, Width) + ScaleY(2));
  Dress(Result, Kind);
end;

function NewKey(Form: TSetupForm; const Caption: String; Right, Top, Kind, Answer: Integer): TNewButton;
begin
  Result := TNewButton.Create(Form);
  Result.Parent := Form;
  Result.Caption := Caption;
  Result.ModalResult := Answer;
  Result.Width := Form.CalculateButtonWidth([Caption]) + ScaleX(24);
  if Result.Width < ScaleX(104) then Result.Width := ScaleX(104);
  Result.SetBounds(Right - Result.Width, Top, Result.Width, ScaleY(34));
  Dress(Result, Kind);
end;

// Behind such a window: the ground, a panel from Top to Foot (none when they are equal) and the icon
procedure DressForm(Form: TSetupForm; Top, Foot: Integer);
var
  G: DWORD;
  Back: TBitmap;
  X: Integer;
begin
  if not Glass then Exit;
  Back := Ground(Form.ClientWidth, Form.ClientHeight, G);
  if Foot > Top then Panel(G, ScaleX(20), Top, Form.ClientWidth - ScaleX(40), Foot - Top);
  if Mirror then X := Form.ClientWidth - ScaleX(68) else X := ScaleX(20);
  Picture(G, X, ScaleY(20), ScaleY(48));
  GdipDeleteGraphics(G);
  SetBack(Form.Handle, Back);
  Paint(Form.Handle, gForm);
  DressTitle(Form.Handle);
end;

var
  AskRetry: HWND; // the first button of the open window, for a timer that answers by itself

// A heading, a note and up to two buttons; the button's number, 0 when the window was closed. Preset: the button Enter
// presses. Escape: that key means the second button.
function Ask(const Heading, Note, First, Second: String; Preset: Integer; Danger, Escape: Boolean): Integer;
var
  Form: TSetupForm;
  Head, Body: TNewStaticText;
  One, Two: TNewButton;
  W, H, Kind: Integer;
begin
  W := ScaleX(460);
  H := TextHeight(Note, 'Alexandria', 10, W - ScaleX(104));
  Kind := TextHeight(Heading, gFace, 12, W - ScaleX(104));
  Form := NewForm(W, ScaleY(20 + 8 + 24 + 34 + 20) + Kind + H);
  try
    Form.Caption := '{#AppName}';
    if Danger then Head := NewText(Form, Heading, gFace, ScaleX(84), ScaleY(20), W - ScaleX(104), 12, gDanger)
    else Head := NewText(Form, Heading, gFace, ScaleX(84), ScaleY(20), W - ScaleX(104), 12, gText);
    Body := NewText(Form, Note, 'Alexandria', ScaleX(84), Head.Top + Head.Height + ScaleY(6), W - ScaleX(104), 10, gMuted);
    Kind := gQuiet;
    if Preset = 2 then Kind := gKey;
    Two := NewKey(Form, Second, W - ScaleX(20), Form.ClientHeight - ScaleY(54), Kind, 102);
    Two.Cancel := Escape;
    Two.Default := Preset = 2;
    Kind := gQuiet;
    if Preset = 1 then Kind := gKey;
    One := NewKey(Form, First, Two.Left - ScaleX(8), Two.Top, Kind, 101);
    One.Default := Preset = 1;
    One.TabOrder := 0;
    Two.TabOrder := 1;
    if Preset = 1 then Form.ActiveControl := One else Form.ActiveControl := Two;
    Form.FlipAndCenterIfNeeded(False, nil, False);
    DressForm(Form, 0, 0);
    AskRetry := One.Handle;
    Result := Form.ShowModal() - 100;
    if Result < 0 then Result := 0;
    AskRetry := 0;
  finally
    Form.Free();
  end;
end;

// ---- Setup's own pages

function MirrorIn(X, W, Room: Integer): Integer;
begin
  if Mirror then Result := Room - X - W else Result := X;
end;

function MirrorX(X, W: Integer): Integer;
begin
  Result := MirrorIn(X, W, WizardForm.ClientWidth);
end;

procedure WizardBack(PageID: Integer); // the ground of one page, with the panel and the fields that lie on it
var
  G: DWORD;
  Back: TBitmap;
  Images: TArrayOfGraphic;
  W, H, Size: Integer;
begin
  W := WizardForm.ClientWidth;
  H := WizardForm.ClientHeight;
  Back := Ground(W, H, G);
  if PageID = wpFinished then
  begin
    Panel(G, ScaleX(24), ScaleY(24), W - ScaleX(48), H - ScaleY(96));
    Size := ScaleY(96);
    Picture(G, (W - Size) div 2, ScaleY(56), Size);
    Pane(G, MirrorX((W + Size) div 2 - ScaleY(26), ScaleY(32)), ScaleY(126), ScaleY(32), ScaleY(32), ScaleY(32), Tone('FF177A84|FF1A7F89'), Tone('FF0E535D|FF0F5862'), $FFFFFFFF, $FFFFFFFF);
    Tick(G, MirrorX((W + Size) div 2 - ScaleY(26), ScaleY(32)), ScaleY(126), ScaleY(32), $FFFFFFFF);
  end
  else
  begin
    Picture(G, MirrorX(ScaleX(26), ScaleY(48)), ScaleY(20), ScaleY(48));
    Panel(G, ScaleX(24), ScaleY(84), W - ScaleX(48), H - ScaleY(156));
    case PageID of
      wpLicense: Field(G, ScaleX(40), ScaleY(134), W - ScaleX(80), H - ScaleY(270));
      wpSelectDir: Field(G, MirrorX(ScaleX(40), W - ScaleX(214)), ScaleY(182), W - ScaleX(214), ScaleY(38));
      wpPreparing:
        if WizardForm.PreparingMemo.Visible then Field(G, ScaleX(40), ScaleY(178), W - ScaleX(80), H - ScaleY(346));
      wpReady: Field(G, ScaleX(40), ScaleY(134), W - ScaleX(80), H - ScaleY(222));
    end;
  end;
  GdipDeleteGraphics(G);
  SetArrayLength(Images, 1);
  Images[0] := Back;
  WizardSetBackImage(Images, False, False, 255);
  SetBack(WizardForm.Handle, Back);
end;

procedure DressWizard();
begin
  Dress(WizardForm.NextButton, gKey);
  Dress(WizardForm.BackButton, gQuiet);
  Dress(WizardForm.CancelButton, gQuiet);
  Dress(WizardForm.DirBrowseButton, gQuiet);
  Dress(WizardForm.PageNameLabel, gText);
  Dress(WizardForm.PageDescriptionLabel, gMuted);
  Dress(WizardForm.LicenseLabel1, gText);
  Dress(WizardForm.LicenseAcceptedRadio, gRadio);
  Dress(WizardForm.LicenseNotAcceptedRadio, gRadio);
  Dress(WizardForm.SelectDirLabel, gText);
  Dress(WizardForm.SelectDirBrowseLabel, gMuted);
  Dress(WizardForm.DiskSpaceLabel, gMuted);
  Dress(WizardForm.SelectTasksLabel, gText);
  Dress(WizardForm.TasksList, gList);
  Dress(WizardForm.ReadyLabel, gText);
  Dress(WizardForm.PreparingLabel, gText);
  Dress(WizardForm.PreparingYesRadio, gRadio);
  Dress(WizardForm.PreparingNoRadio, gRadio);
  Dress(WizardForm.StatusLabel, gText);
  Dress(WizardForm.FilenameLabel, gMuted + gPath);
  Dress(WizardForm.ProgressGauge, gBar);
  Dress(Percent, gAccent);
  Dress(WizardForm.FinishedHeadingLabel, gText + gCentre);
  Dress(WizardForm.FinishedLabel, gMuted + gCentre);
  Dress(WizardForm.RunList, gList);
end;

procedure FieldColours(Edit: TEdit);
begin
  Edit.BorderStyle := bsNone;
  Edit.StyleElements := [];
  Edit.Color := Plain(Tone('FFFBFDFD|FF1E2B2F'));
  Edit.Font.Color := TextTone(gText);
end;

// the license's lines as wide as its box: the same words, without the breaks inside its paragraphs
function Unbroken(const Text: String): String;
begin
  Result := Text;
  StringChangeEx(Result, #13#10, #10, True);
  StringChangeEx(Result, #13, #10, True);
  StringChangeEx(Result, #10#10, #1, True);
  StringChangeEx(Result, #10, ' ', True);
  StringChangeEx(Result, #1, #13#10#13#10, True);
end;

procedure LicenseText(Wnd: HWND); // in the colour of the page, and from the left: it is in English in both languages
var
  Look: TGlassLetters;
  Form: TGlassParagraph;
begin
  Look.Size := 92;
  Look.Mask := $40000000; // CFM_COLOR
  Look.Colour := TextTone(gText);
  SetLetters(Wnd, $444, 4, Look); // EM_SETCHARFORMAT, all of it
  Form.Size := 156;
  Form.Mask := $10008; // PFM_RTLPARA (off), PFM_ALIGNMENT
  Form.Align := 1; // PFA_LEFT
  SendMessage(Wnd, $B1, 0, -1); // EM_SETSEL: all of it
  SetParagraph(Wnd, $447, 0, Form); // EM_SETPARAFORMAT
  SendMessage(Wnd, $B1, 0, 0);
end;

<event('InitializeWizard')>
procedure GlassWizard();
var
  W, H, X, In_: Integer;
begin
  if not Glass then Exit;
  try
    W := WizardForm.ClientWidth;
    H := WizardForm.ClientHeight;
    WizardForm.WizardSmallBitmapImage.Visible := False;
    WizardForm.WizardBitmapImage.Visible := False;
    WizardForm.WizardBitmapImage2.Visible := False;
    WizardForm.SelectDirBitmapImage.Visible := False;

    // the head: icon, title, one line below it
    WizardForm.MainPanel.SetBounds(0, 0, W, ScaleY(80));
    WizardForm.PageNameLabel.AutoSize := False;
    WizardForm.PageNameLabel.Font.Name := gFace;
    WizardForm.PageNameLabel.Font.Style := [];
    WizardForm.PageNameLabel.Font.Size := 14;
    WizardForm.PageNameLabel.SetBounds(ScaleX(88), ScaleY(16), W - ScaleX(112), ScaleY(30));
    WizardForm.PageDescriptionLabel.AutoSize := False;
    WizardForm.PageDescriptionLabel.SetBounds(ScaleX(88), ScaleY(46), W - ScaleX(112), ScaleY(26));

    // the keys; the pages end above them
    WizardForm.OuterNotebook.SetBounds(0, 0, W, H - ScaleY(64));
    X := W - ScaleX(24);
    WizardForm.CancelButton.SetBounds(X - ScaleX(112), H - ScaleY(53), ScaleX(112), ScaleY(34));
    WizardForm.NextButton.SetBounds(X - ScaleX(242), H - ScaleY(53), ScaleX(122), ScaleY(34));
    WizardForm.BackButton.SetBounds(X - ScaleX(362), H - ScaleY(53), ScaleX(112), ScaleY(34));

    // everything else lies in the panel
    WizardForm.InnerNotebook.SetBounds(ScaleX(40), ScaleY(100), W - ScaleX(80), H - ScaleY(188));
    In_ := WizardForm.InnerNotebook.Width;
    H := WizardForm.InnerNotebook.Height;
    WizardForm.LicenseLabel1.SetBounds(0, 0, In_, ScaleY(28));
    WizardForm.LicenseMemo.BorderStyle := bsNone;
    WizardForm.LicenseMemo.StyleElements := [seBorder];
    WizardForm.LicenseMemo.Color := Plain(Tone('FFFBFDFD|FF1E2B2F'));
    WizardForm.LicenseMemo.Text := Unbroken(WizardForm.LicenseMemo.Text);
    WizardForm.LicenseMemo.SetBounds(ScaleX(12), ScaleY(42), In_ - ScaleX(16), H - ScaleY(98));
    WizardForm.LicenseAcceptedRadio.SetBounds(0, H - ScaleY(32), In_ div 2 - ScaleX(4), ScaleY(32));
    WizardForm.LicenseNotAcceptedRadio.SetBounds(In_ div 2 + ScaleX(4), H - ScaleY(32), In_ div 2 - ScaleX(4), ScaleY(32));

    WizardForm.SelectDirLabel.AutoSize := False;
    WizardForm.SelectDirLabel.SetBounds(0, 0, In_, ScaleY(26));
    WizardForm.SelectDirBrowseLabel.AutoSize := False;
    WizardForm.SelectDirBrowseLabel.SetBounds(0, ScaleY(28), In_, ScaleY(46));
    FieldColours(WizardForm.DirEdit);
    WizardForm.DirEdit.SetBounds(ScaleX(14), ScaleY(90), In_ - ScaleX(162), ScaleY(24));
    WizardForm.DirBrowseButton.SetBounds(In_ - ScaleX(124), ScaleY(84), ScaleX(124), ScaleY(34));
    WizardForm.DiskSpaceLabel.AutoSize := False;
    WizardForm.DiskSpaceLabel.SetBounds(0, H - ScaleY(26), In_, ScaleY(26));

    WizardForm.SelectTasksLabel.AutoSize := False;
    WizardForm.SelectTasksLabel.SetBounds(0, 0, In_, ScaleY(28));
    WizardForm.TasksList.BorderStyle := bsNone;
    WizardForm.TasksList.MinItemHeight := ScaleY(32);
    WizardForm.TasksList.SetBounds(0, ScaleY(36), In_, H - ScaleY(36));

    WizardForm.ReadyMemo.BorderStyle := bsNone;
    WizardForm.ReadyMemo.StyleElements := [seBorder];
    WizardForm.ReadyMemo.Color := Plain(Tone('FFFBFDFD|FF1E2B2F'));
    WizardForm.ReadyMemo.Font.Color := TextTone(gText);
    WizardForm.ReadyMemo.ScrollBars := ssNone;
    WizardForm.ReadyMemo.WordWrap := True;

    WizardForm.PreparingMemo.BorderStyle := bsNone;
    WizardForm.PreparingMemo.StyleElements := [seBorder];
    WizardForm.PreparingMemo.Color := Plain(Tone('FFFBFDFD|FF1E2B2F'));
    WizardForm.PreparingMemo.Font.Color := TextTone(gText);
    WizardForm.PreparingMemo.ScrollBars := ssNone;

    // progress: how far in figures, what is done now, the bar, the file
    Percent := TNewStaticText.Create(WizardForm);
    Percent.Parent := WizardForm.InstallingPage;
    Percent.AutoSize := False;
    Percent.Font.Name := gFace;
    Percent.Font.Size := 28;
    Percent.SetBounds(0, ScaleY(48), In_, ScaleY(60));
    WizardForm.StatusLabel.AutoSize := False;
    WizardForm.StatusLabel.SetBounds(0, ScaleY(112), In_, ScaleY(26));
    WizardForm.ProgressGauge.SetBounds(0, ScaleY(146), In_, ScaleY(14));
    WizardForm.FilenameLabel.AutoSize := False;
    WizardForm.FilenameLabel.SetBounds(0, ScaleY(172), In_, ScaleY(26));

    WizardForm.FinishedHeadingLabel.AutoSize := False;
    WizardForm.FinishedHeadingLabel.Font.Name := gFace;
    WizardForm.FinishedHeadingLabel.Font.Style := [];
    WizardForm.FinishedHeadingLabel.Font.Size := 16;
    WizardForm.FinishedHeadingLabel.SetBounds(ScaleX(48), ScaleY(172), W - ScaleX(96), ScaleY(38));
    WizardForm.FinishedLabel.AutoSize := False;
    WizardForm.RunList.BorderStyle := bsNone;
    WizardForm.RunList.MinItemHeight := ScaleY(34);
    WizardBack(wpLicense);
    DressWizard();
    DressTitle(WizardForm.Handle);
  except
    Log('ZLM: painting stopped: ' + GetExceptionMessage);
  end;
end;

<event('CurPageChanged')>
procedure GlassPage(PageID: Integer);
var
  W, Wide, High: Integer;
begin
  if not Glass then Exit;
  try
    W := WizardForm.ClientWidth;
    if PageID = wpFinished then
    begin
      WizardForm.NextButton.Left := MirrorX(W - ScaleX(24) - WizardForm.NextButton.Width, WizardForm.NextButton.Width); // alone here: at the edge
      WizardForm.FinishedLabel.SetBounds(ScaleX(64), ScaleY(212), W - ScaleX(128), ScaleY(76));
      Wide := 0;
      if WizardForm.RunList.Items.Count > 0 then Wide := TextWidth(WizardForm.RunList.ItemCaption[0]) + ScaleX(44);
      WizardForm.RunList.SetBounds((W - Wide) div 2, ScaleY(294), Wide, ScaleY(40));
    end
    else if PageID = wpReady then // Inno Setup lays this one out again each time
    begin
      Wide := WizardForm.InnerNotebook.Width;
      WizardForm.ReadyLabel.SetBounds(0, 0, Wide, ScaleY(28));
      WizardForm.ReadyMemo.SetBounds(MirrorIn(ScaleX(14), Wide - ScaleX(24), Wide), ScaleY(44), Wide - ScaleX(24), WizardForm.InnerNotebook.Height - ScaleY(54));
    end
    else if (PageID = wpPreparing) and WizardForm.PreparingMemo.Visible then // the apps that keep files open; laid out again too
    begin
      Wide := WizardForm.InnerNotebook.Width;
      High := WizardForm.InnerNotebook.Height;
      WizardForm.PreparingLabel.SetBounds(MirrorIn(ScaleX(28), Wide - ScaleX(28), Wide), 0, Wide - ScaleX(28), ScaleY(70));
      WizardForm.PreparingMemo.SetBounds(ScaleX(14), ScaleY(88), Wide - ScaleX(28), High - ScaleY(178));
      WizardForm.PreparingYesRadio.SetBounds(0, High - ScaleY(66), Wide, ScaleY(32));
      WizardForm.PreparingNoRadio.SetBounds(0, High - ScaleY(32), Wide, ScaleY(32));
    end;
    if PageID = wpLicense then LicenseText(WizardForm.LicenseMemo.Handle);
    WizardBack(PageID);
    DressWizard();
  except
    Log('ZLM: painting stopped: ' + GetExceptionMessage);
  end;
end;

<event('CancelButtonClick')>
procedure GlassLeave(PageID: Integer; var Cancel, Confirm: Boolean);
begin
  if not Glass or not Confirm or (PageID = wpInstalling) then Exit;
  Confirm := False;
  Cancel := Ask(CustomMessage('Leave'), CustomMessage('LeaveNote'), CustomMessage('LeaveButton'), CustomMessage('StayButton'), 2, False, True) = 1;
end;

<event('CurInstallProgressChanged')>
procedure GlassProgress(CurProgress, MaxProgress: Integer);
var
  Text: String;
begin
  if (Percent = nil) or (MaxProgress <= 0) then Exit;
  Text := IntToStr(CurProgress * 100 / MaxProgress) + '%';
  if Percent.Caption <> Text then Percent.Caption := Text;
end;

// ---- Uninstall

<event('InitializeUninstallProgressForm')>
procedure GlassUninstall();
var
  Form: TUninstallProgressForm;
  G: DWORD;
  Back: TBitmap;
  Images: TArrayOfGraphic;
  W, H, X: Integer;
begin
  if not Glass then Exit;
  try
    Form := UninstallProgressForm;
    W := Form.ClientWidth;
    H := Form.ClientHeight;
    Form.WizardSmallBitmapImage.Visible := False;
    Form.OuterNotebook.SetBounds(0, 0, W, H - ScaleY(64));
    Form.MainPanel.SetBounds(0, 0, W, ScaleY(80));
    Form.PageNameLabel.AutoSize := False;
    Form.PageNameLabel.Font.Name := gFace;
    Form.PageNameLabel.Font.Style := [];
    Form.PageNameLabel.Font.Size := 14;
    Form.PageNameLabel.SetBounds(ScaleX(88), ScaleY(16), W - ScaleX(112), ScaleY(30));
    Form.PageDescriptionLabel.AutoSize := False;
    Form.PageDescriptionLabel.SetBounds(ScaleX(88), ScaleY(46), W - ScaleX(112), ScaleY(26));
    Form.InnerNotebook.SetBounds(ScaleX(40), ScaleY(100), W - ScaleX(80), H - ScaleY(188));
    Form.StatusLabel.AutoSize := False;
    Form.StatusLabel.SetBounds(0, ScaleY(84), Form.InnerNotebook.Width, ScaleY(26));
    Form.ProgressBar.SetBounds(0, ScaleY(118), Form.InnerNotebook.Width, ScaleY(14));
    Form.CancelButton.SetBounds(W - ScaleX(136), H - ScaleY(53), ScaleX(112), ScaleY(34));
    if Mirror then X := W - ScaleX(26) - ScaleY(48) else X := ScaleX(26);
    Back := Ground(W, H, G);
    Picture(G, X, ScaleY(20), ScaleY(48));
    Panel(G, ScaleX(24), ScaleY(84), W - ScaleX(48), H - ScaleY(156));
    GdipDeleteGraphics(G);
    SetArrayLength(Images, 1);
    Images[0] := Back;
    WizardSetBackImage(Images, False, False, 255);
    SetBack(Form.Handle, Back);
    Dress(Form.CancelButton, gQuiet);
    Dress(Form.PageNameLabel, gText);
    Dress(Form.PageDescriptionLabel, gMuted);
    Dress(Form.StatusLabel, gText);
    Dress(Form.ProgressBar, gBar);
    DressTitle(Form.Handle);
  except
    Log('ZLM: painting stopped: ' + GetExceptionMessage);
  end;
end;
