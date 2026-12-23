using System;

namespace FreeWarlockPacts.Core.World
{
    /// <summary>
    /// Trasforma una strada che avanza a scalini (la simulazione muove la compagnia una volta per tick) in un cammino a passo costante.
    /// Impara la velocità dagli scalini e resta indietro di circa un tick, così ha sempre strada davanti e non rallenta mai tra l'uno e l'altro.
    /// </summary>
    public sealed class SmoothWalk
    {
        private const float Jump = 6f, FirstInterval = 1f;

        private float _target, _shown, _speed, _pace, _step, _since, _interval;
        private bool _started, _still, _measured;

        public float Shown => _shown;

        /// <summary>
        /// Arrivata a un incrocio la compagnia fa solo l'ultimo pezzetto di strada e il resto del passo si perde: per la scena quel passo vale intero,
        /// se no il paesaggio si fermerebbe un attimo a ogni incrocio. <paramref name="step"/> è la strada di un tick.
        /// </summary>
        public static float WholeSteps(float moved, float step) =>
            moved <= 0f || step <= 0f ? moved : (float)Math.Ceiling(moved / step - 0.01f) * step;

        /// <summary>Un frame: <paramref name="target"/> è la strada fatta secondo la simulazione, <paramref name="dt"/> i secondi passati.</summary>
        public float Advance(float target, float dt)
        {
            // All'inizio, o per un salto grande, si va subito lì.
            if (!_started || Math.Abs(target - _target) > Jump || target < _shown - 0.01f)
            {
                _started = true;
                _target = _shown = target;
                _speed = _pace = _step = _since = 0f;
                _interval = FirstInterval;
                _still = true;
                _measured = false;
                return _shown;
            }
            _since += dt;
            if (target != _target)
            {
                var step = target - _target;
                if (_still)
                {
                    // Si riparte: quanto è durata la sosta non dice nulla sulla velocità.
                    if (_pace <= 0f) _pace = step / _interval;
                    _still = false;
                }
                else
                {
                    // La prima misura vale tutta, le altre si mediano.
                    var weight = _measured ? 0.3f : 1f;
                    _measured = true;
                    _interval = Math.Max(0.02f, _interval + (_since - _interval) * weight);
                    _pace += (step / _interval - _pace) * weight;
                }
                _step = step;
                _target = target;
                _since = 0f;
            }
            else if (_since > _interval * 2f) _still = true;

            var left = _target - _shown;
            float want;
            if (_still) want = Math.Min(_pace, left * 3f); // il mondo è fermo: si arriva e ci si ferma con dolcezza
            else
            {
                // Quanta strada dovrebbe mancare a questo punto del tick; se manca di più si accelera appena, se manca di meno si rallenta.
                var expected = _step * (1.25f - Math.Min(1f, _since / _interval));
                want = _pace + (left - expected) * 0.6f;
            }
            _speed += (Math.Max(0f, want) - _speed) * (1f - (float)Math.Exp(-dt * 6f));
            _shown = Math.Min(_target, _shown + _speed * dt);
            return _shown;
        }
    }
}
