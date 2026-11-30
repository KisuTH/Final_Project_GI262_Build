using UnityEngine;
using UnityEngine.UI;

namespace ColorShiftKnight.Gameplay
{
    // Plays a list of sprites one after another on an Image (a simple flip-book animation).
    public class PieceFrameAnimator : MonoBehaviour
    {
        private Image _image;
        private Sprite[] _frames;
        private float _framesPerSecond = 12f;
        private float _timer;
        private int _index;
        private float _pixelScale;

        // When playOnce is true, _frames are played one time and then _afterFrames loop.
        private bool _playOnce;
        private Sprite[] _afterFrames;
        private float _afterFps = 12f;

        // Every frame is sized with this scale, so a frame that is drawn taller really looks taller.
        // 0 = do not touch the size of the Image.
        public void SetScale(float pixelScale)
        {
            _pixelScale = pixelScale;
        }

        // frames = null (or empty) stops the animation and leaves the Image as it is.
        public void Play(Sprite[] frames, float framesPerSecond)
        {
            if (_image == null)
            {
                _image = GetComponent<Image>();
            }
            // A walk that is still playing goes on, and then continues with these frames.
            if (_playOnce && frames == _afterFrames)
            {
                _afterFps = framesPerSecond;
                return;
            }
            _playOnce = false;
            if (frames != _frames)
            {
                _frames = frames;
                _index = 0;
                _timer = 0f;
            }
            _framesPerSecond = framesPerSecond;
        }

        // Plays "first" one time from the beginning, then "after" in a loop.
        public void PlayOnce(Sprite[] first, float firstFps, Sprite[] after, float afterFps)
        {
            if (_image == null)
            {
                _image = GetComponent<Image>();
            }
            _frames = first;
            _framesPerSecond = firstFps;
            _afterFrames = after;
            _afterFps = afterFps;
            _playOnce = true;
            _index = 0;
            _timer = 0f;
            ShowFrame();
        }

        private void Update()
        {
            if (_frames == null || _frames.Length == 0 || _framesPerSecond <= 0f)
            {
                return;
            }

            _timer += Time.deltaTime;
            float frameTime = 1f / _framesPerSecond;
            while (_timer >= frameTime)
            {
                _timer -= frameTime;
                _index++;
                if (_index >= _frames.Length)
                {
                    _index = 0;
                    if (_playOnce)
                    {
                        _playOnce = false;
                        _frames = _afterFrames;
                        _framesPerSecond = _afterFps;
                        if (_frames == null || _frames.Length == 0 || _framesPerSecond <= 0f)
                        {
                            return;
                        }
                        frameTime = 1f / _framesPerSecond;
                    }
                }
            }
            ShowFrame();
        }

        private void ShowFrame()
        {
            if (_frames == null || _frames.Length == 0 || _image == null)
            {
                return;
            }
            Sprite sprite = _frames[_index];
            _image.sprite = sprite;
            if (_pixelScale > 0f)
            {
                _image.rectTransform.sizeDelta = new Vector2(sprite.rect.width * _pixelScale, sprite.rect.height * _pixelScale);
            }
        }
    }
}
