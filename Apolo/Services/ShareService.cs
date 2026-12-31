using Models;
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;

namespace Apolo.Services
{
    [ComImport]
    [Guid("3A3DCD6C-3EAB-43DC-BCDE-45671CE800C8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDataTransferManagerInterop
    {
        IntPtr GetForWindow(IntPtr hwnd, ref Guid riid);
        void ShowShareUIForWindow(IntPtr hwnd);
    }

    public sealed class ShareService : IShareService
    {
        private static readonly Guid DataTransferManagerIid =
            new("A5CAEE9B-8708-49D1-8D36-67D25A8DA00C");

        private IDataTransferManagerInterop? _interop;
        private DataTransferManager? _shareManager;
        private IntPtr _hwnd;

        private StorageFile? _documentToShare;
        private string _shareTitle = string.Empty;
        private string _shareMessage = string.Empty;

        public async Task ShareFileAsync(string title, string message, string attachmentFilePath)
        {
            EnsureShareManagerInitialized();

            _documentToShare = await StorageFile.GetFileFromPathAsync(attachmentFilePath);
            _shareTitle = title;
            _shareMessage = message;

            _interop!.ShowShareUIForWindow(_hwnd);
        }

        private void EnsureShareManagerInitialized()
        {
            if (App.Current is not App app || app.MainWindow is null)
                throw new InvalidOperationException(Loc.Share_MainWindowUnavailable);

            IntPtr hwnd = WinRT.Interop.WindowNative.GetWindowHandle(app.MainWindow);
            if (_shareManager is not null && _hwnd == hwnd)
                return;

            if (_shareManager is not null)
            {
                _shareManager.DataRequested -= OnDataRequested;
            }

            _hwnd = hwnd;
            _interop = DataTransferManager.As<IDataTransferManagerInterop>();

            Guid iid = DataTransferManagerIid;
            IntPtr managerPtr = _interop.GetForWindow(_hwnd, ref iid);
            _shareManager = WinRT.MarshalInterface<DataTransferManager>.FromAbi(managerPtr);
            _shareManager.DataRequested += OnDataRequested;
        }

        private void OnDataRequested(DataTransferManager sender, DataRequestedEventArgs args)
        {
            var data = args.Request.Data;

            data.Properties.Title = _shareTitle;
            data.Properties.Description = _shareMessage;

            if (!string.IsNullOrWhiteSpace(_shareMessage))
            {
                data.SetText(_shareMessage);
            }

            if (_documentToShare is not null)
            {
                data.SetStorageItems(new IStorageItem[] { _documentToShare });
            }
            else
            {
                args.Request.FailWithDisplayText(Loc.Share_NoDocumentAvailable);
            }
        }
    }
}
