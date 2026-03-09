using System;
using System.Threading;

namespace isms_bv1.Helper
{
    public class CancellationManager : IDisposable
    {
        private CancellationTokenSource _cts;

        public CancellationManager()
        {
            _cts = new CancellationTokenSource();
        }

        public CancellationToken Token => _cts.Token;

        public void Cancel()
        {
            if (!_cts.IsCancellationRequested)
            {
                _cts.Cancel();
            }
        }

        public void Reset()
        {
            if (_cts != null)
            {
                _cts.Dispose();
            }

            _cts = new CancellationTokenSource();
        }

        public void Dispose()
        {
            _cts?.Dispose();
        }
    }
}
