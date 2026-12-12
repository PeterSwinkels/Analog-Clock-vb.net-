'This module's imports and settings.
Option Compare Binary
Option Explicit On
Option Infer Off
Option Strict On

Imports System
Imports System.DateTime
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Math
Imports System.Windows.Forms

'This control contains the procedures for drawing an analog clock.
Public Class AnalogClockControl
   Private Const CLOCK_LINE_WIDTH As Integer = 2            'Defines the width of the lines used to draw the clock.
   Private Const CLOCK_SIZE As Integer = 120                'Defines the clock face's diameter in pixels.
   Private Const HAND_NUT_SIZE As Integer = 3               'Defines the hands' nut size.
   Private Const HOURS_TO_DEGREES As Integer = 30           'Defines the value used to convert hours to degrees.
   Private Const LARGE_MARK_INTERVAL As Integer = 3         'Defines the interval between the large marks in hours.
   Private Const MINUTES_TO_DEGREES As Integer = 6          'Defines the value used to convert minutes to degrees.
   Private Const MINUTES_TO_FRACTION As Double = 1 / 60     'Defines the value used to convert minutes to the fractional part of an hour.
   Private Const SECONDS_TO_DEGREES As Integer = 6          'Defines the value used to convert seconds to degrees.
   Private Const TWELVE_HOUR_ANGLE As Integer = -90         'Defines the angle for noon/midnight in degrees.

   Private Const CLOCK_X As Integer = CInt(CLOCK_SIZE * 1.1)                   'Defines the clock face's horizontal center in pixels.
   Private Const CLOCK_Y As Integer = CInt(CLOCK_SIZE * 1.1)                   'Defines the clock face's vertical center in pixels.
   Private Const DEGREES_PER_RADIAN As Double = 180 / PI                       'Defines the number of degrees per radian.
   Private Const HOUR_HAND_LENGTH As Integer = CInt(CLOCK_SIZE / 1.6)          'Defines the hour hand's length.
   Private Const LARGE_MARK_LENGTH As Integer = CInt(HOUR_HAND_LENGTH / 2.5)   'Defines the size of the markings used to mark every third hour.
   Private Const MINUTE_HAND_LENGTH As Integer = CInt(HOUR_HAND_LENGTH * 1.5)  'Defines the minutes hand's length.
   Private Const SECOND_HAND_LENGTH As Integer = CInt(HOUR_HAND_LENGTH * 1.5)  'Defines the seconds hand's length.
   Private Const SMALL_MARK_LENGTH As Integer = CInt(LARGE_MARK_LENGTH / 2)    'Defines the size of the marking's used to mark the hours.

   Public Event HandleException(ExceptionO As Exception)                                      'Defines the exception event.
   Private ControlToolTip As New ToolTip                                                       'Contains this control's tooltip.
   Private WithEvents AnalogClockTimer As New Timer With {.Enabled = True, .Interval = 1000}   'Contains the timer that powers the clock.

   'This procedure initializes this control.
   Public Sub New()
      Try
         InitializeComponent()
         Me.DoubleBuffered = True
         Me.Invalidate()
         ControlToolTip.SetToolTip(Me, "Click near the face's edge or use the plus key to set the time.")
      Catch ExceptionO As Exception
         RaiseEvent HandleException(ExceptionO)
      End Try
   End Sub

   'This procedure handles the user's keystrokes.
   Private Sub AnalogClockControl_KeyDown(sender As Object, e As KeyEventArgs) Handles Me.KeyDown
      Try
         Dim Time As TimeSpan = CurrentTime()

         If e.KeyCode = Keys.Add Then
            With Time
               If e.Shift Then
                  Time = Time.Add(TimeSpan.FromHours(1))
               Else
                  Time = Time.Add(TimeSpan.FromMinutes(1))
               End If
               CurrentTime(, NewHour:=Time.Hours Mod 12, NewMinute:=Time.Minutes)
               Me.Invalidate()
            End With
         End If
      Catch ExceptionO As Exception
         RaiseEvent HandleException(ExceptionO)
      End Try
   End Sub

   'This procedure gives the command to change the time being displayed.
   Private Sub AnalogClockControl_MouseUp(sender As Object, e As MouseEventArgs) Handles Me.MouseUp
      Try
         Select Case e.Button
            Case MouseButtons.Middle
               CurrentTime(, NewHour:=CInt((GetAngle(e.X, e.Y) - TWELVE_HOUR_ANGLE) / HOURS_TO_DEGREES), NewMinute:=0)
            Case MouseButtons.Left
               CurrentTime(, NewHour:=CInt((GetAngle(e.X, e.Y) - TWELVE_HOUR_ANGLE) / HOURS_TO_DEGREES))
            Case MouseButtons.Right
               CurrentTime(, , NewMinute:=CInt((GetAngle(e.X, e.Y) - TWELVE_HOUR_ANGLE) / MINUTES_TO_DEGREES))
         End Select

         Me.Invalidate()
      Catch ExceptionO As Exception
         RaiseEvent HandleException(ExceptionO)
      End Try
   End Sub

   'This procedure gives the command to draw the clock.
   Private Sub AnalogClockControl_Paint(sender As Object, e As PaintEventArgs) Handles Me.Paint
      Try
         DrawClock(CurrentTime(), e.Graphics)
      Catch ExceptionO As Exception
         RaiseEvent HandleException(ExceptionO)
      End Try
   End Sub

   'This procedure sets this control's size.
   Private Sub AnalogClockControl_VisibleChanged(sender As Object, e As EventArgs) Handles Me.VisibleChanged
      Try
         Me.Size = New Size(CInt(CLOCK_SIZE * 2.2), CInt(CLOCK_SIZE * 2.2))
      Catch ExceptionO As Exception
         RaiseEvent HandleException(ExceptionO)
      End Try
   End Sub

   'This procedure gives the command to display an analog clock.
   Private Sub AnalogClockTimer_Tick(sender As Object, e As EventArgs) Handles AnalogClockTimer.Tick
      Try
         CurrentTime(Advance:=True)
         Me.Invalidate()
      Catch ExceptionO As Exception
         RaiseEvent HandleException(ExceptionO)
      End Try
   End Sub

   'This procedure manages the time displayed by the clock.
   Private Function CurrentTime(Optional Advance As Boolean = False, Optional NewHour As Integer? = Nothing, Optional NewMinute As Integer? = Nothing, Optional NewSecond As Integer? = Nothing) As TimeSpan
      Try
         Static Time As TimeSpan = Now.TimeOfDay

         If Advance Then
            Time = Time.Add(TimeSpan.FromSeconds(1))
         Else
            Time = New TimeSpan(If(NewHour.HasValue, NewHour.Value, Time.Hours),
                                If(NewMinute.HasValue, NewMinute.Value, Time.Minutes),
                                If(NewSecond.HasValue, NewSecond.Value, Time.Seconds))
         End If

         Return New TimeSpan(Time.Hours Mod 12, Time.Minutes, Time.Seconds)
      Catch ExceptionO As Exception
         RaiseEvent HandleException(ExceptionO)
      End Try

      Return TimeSpan.Zero
   End Function

   'This procedure draws an analog clock displaying the specified time.
   Private Sub DrawClock(DisplayedTime As TimeSpan, Canvas As Graphics)
      Try
         Dim HourAngle As New Single
         Dim MarkLength As New Integer
         Dim MinuteAngle As New Single
         Dim SecondAngle As New Single
         Dim State As GraphicsState = Nothing

         With Canvas
            .SmoothingMode = SmoothingMode.AntiAlias
            .Clear(Me.BackColor)

            Using BluePen As New Pen(Color.Blue, CLOCK_LINE_WIDTH)
               .DrawEllipse(BluePen, CLOCK_X - CLOCK_SIZE, CLOCK_Y - CLOCK_SIZE, CLOCK_SIZE * 2, CLOCK_SIZE * 2)
            End Using

            .TranslateTransform(CLOCK_X, CLOCK_Y)

            Using YellowPen As New Pen(Color.Yellow, CLOCK_LINE_WIDTH)
               For HourOnFace As Integer = 0 To 11
                  MarkLength = If(HourOnFace Mod LARGE_MARK_INTERVAL = 0, LARGE_MARK_LENGTH, SMALL_MARK_LENGTH)
                  .DrawLine(YellowPen, 0, -CLOCK_SIZE, 0, -(CLOCK_SIZE - MarkLength))
                  .RotateTransform(HOURS_TO_DEGREES)
               Next HourOnFace
            End Using

            HourAngle = CSng((DisplayedTime.Hours + DisplayedTime.Minutes * MINUTES_TO_FRACTION) * HOURS_TO_DEGREES)
            State = .Save()
            .RotateTransform(HourAngle)
            Using GreenPen As New Pen(Color.Green, CLOCK_LINE_WIDTH)
               .DrawLine(GreenPen, 0, 0, 0, -HOUR_HAND_LENGTH)
            End Using
            .Restore(State)

            MinuteAngle = CSng(DisplayedTime.Minutes * MINUTES_TO_DEGREES)
            State = .Save()
            .RotateTransform(MinuteAngle)
            Using GreenPen As New Pen(Color.Green, CLOCK_LINE_WIDTH)
               .DrawLine(GreenPen, 0, 0, 0, -MINUTE_HAND_LENGTH)
            End Using
            .Restore(State)

            SecondAngle = CSng(DisplayedTime.Seconds * SECONDS_TO_DEGREES)
            State = .Save()
            .RotateTransform(SecondAngle)
            Using RedPen As New Pen(Color.Red, CLOCK_LINE_WIDTH)
               .DrawLine(RedPen, 0, 0, 0, -SECOND_HAND_LENGTH)
            End Using
            .Restore(State)

            .DrawEllipse(Pens.White, CSng(-HAND_NUT_SIZE / 2), CSng(-HAND_NUT_SIZE / 2), HAND_NUT_SIZE, HAND_NUT_SIZE)
            .ResetTransform()
         End With
      Catch ExceptionO As Exception
         RaiseEvent HandleException(ExceptionO)
      End Try
   End Sub

   'This procedure converts the specified hand tip position to an angle relative to the clock's center.
   Private Function GetAngle(HandTipX As Integer, HandTipY As Integer) As Integer
      Try
         Dim Angle As Double = Atan2(HandTipY - CLOCK_Y, HandTipX - CLOCK_X) * DEGREES_PER_RADIAN

         Return CInt(If(Angle < 0, Angle + 360, Angle))
      Catch ExceptionO As Exception
         RaiseEvent HandleException(ExceptionO)
      End Try

      Return Nothing
   End Function
End Class
