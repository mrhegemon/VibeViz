#import <UIKit/UIKit.h>
#import <UniformTypeIdentifiers/UniformTypeIdentifiers.h>
#include <TargetConditionals.h>
#include <string.h>

// UIKit owns presentation. The Unity coroutine retains the request until
// UserClipLoader has finished reading the imported copy, including on errors.
enum VVTrackState { VVTrackWaiting = 0, VVTrackReady = 1, VVTrackCancelled = -1, VVTrackFailed = -2 };

@interface VVTrackImport : NSObject <UIDocumentPickerDelegate, UIAdaptivePresentationControllerDelegate>
@property (atomic) VVTrackState state;
@property (atomic, strong) NSURL *importURL;
@property (nonatomic, weak) UIDocumentPickerViewController *picker;
- (void)present;
- (void)finish;
@end

@implementation VVTrackImport

- (void)present {
    UIViewController *host = nil;
    for (UIScene *scene in UIApplication.sharedApplication.connectedScenes) {
        if (scene.activationState != UISceneActivationStateForegroundActive ||
            ![scene isKindOfClass:UIWindowScene.class]) continue;
        host = ((UIWindowScene *)scene).keyWindow.rootViewController;
        if (host) break;
    }
#if !TARGET_OS_VISION
    // Some Unity iOS exports still run without a scene manifest.
    id<UIApplicationDelegate> delegate = UIApplication.sharedApplication.delegate;
    if (!host && [delegate respondsToSelector:@selector(window)])
        host = delegate.window.rootViewController;
#endif
    if (!host.viewIfLoaded.window || host.presentedViewController || host.isBeingDismissed) {
        self.state = VVTrackFailed;
        return;
    }

    NSMutableArray<UTType *> *types = [NSMutableArray array];
    for (NSString *ext in @[@"mp3", @"wav", @"ogg"]) {
        UTType *type = [UTType typeWithFilenameExtension:ext conformingToType:UTTypeAudio];
        if (type) [types addObject:type];
    }
    if (!types.count) {
        self.state = VVTrackFailed;
        return;
    }
    UIDocumentPickerViewController *picker =
        [[UIDocumentPickerViewController alloc] initForOpeningContentTypes:types asCopy:YES];
    picker.allowsMultipleSelection = NO;
    picker.delegate = self;
    picker.presentationController.delegate = self;
    self.picker = picker;
    [host presentViewController:picker animated:YES completion:nil];
    dispatch_async(dispatch_get_main_queue(), ^{
        if (self.state == VVTrackWaiting && !picker.presentingViewController)
            self.state = VVTrackFailed;
    });
}

- (void)documentPicker:(UIDocumentPickerViewController *)picker didPickDocumentsAtURLs:(NSArray<NSURL *> *)urls {
    if (self.state != VVTrackWaiting) return;
    NSURL *url = urls.firstObject;
    if (!url.isFileURL || !url.path.length) {
        self.state = VVTrackFailed;
        return;
    }
    self.importURL = url;
    self.state = VVTrackReady;
}

- (void)documentPickerWasCancelled:(UIDocumentPickerViewController *)picker {
    if (self.state == VVTrackWaiting) self.state = VVTrackCancelled;
}

- (void)presentationControllerDidDismiss:(UIPresentationController *)presentationController {
    if (self.state == VVTrackWaiting) self.state = VVTrackCancelled;
}

- (void)finish {
    UIDocumentPickerViewController *picker = self.picker;
    picker.delegate = nil;
    picker.presentationController.delegate = nil;
    if (self.state == VVTrackWaiting && picker.presentingViewController)
        [picker dismissViewControllerAnimated:YES completion:nil];

    // Only remove a picker-created copy in our own temporary directory.
    // Leave other URLs to the system, including any outside the sandbox.
    NSString *folder = [NSTemporaryDirectory() stringByResolvingSymlinksInPath];
    NSString *path = self.importURL.path.stringByResolvingSymlinksInPath;
    if (folder.length && [path hasPrefix:[folder stringByAppendingString:@"/"]])
        [NSFileManager.defaultManager removeItemAtURL:self.importURL error:nullptr];
}
@end

extern "C" void *VVBeginTrackImport(void) {
    VVTrackImport *request = [VVTrackImport new];
    dispatch_async(dispatch_get_main_queue(), ^{ [request present]; });
    return (__bridge_retained void *)request;
}

// The caller supplies the buffer. Positive values are byte counts, zero waits,
// and negative values distinguish cancellation from a presentation error.
extern "C" int VVPollTrackImport(void *handle, char *buffer, int capacity) {
    VVTrackImport *request = (__bridge VVTrackImport *)handle;
    VVTrackState state = request.state;
    if (state != VVTrackReady) return state;
    if (![request.importURL.path getCString:buffer maxLength:capacity encoding:NSUTF8StringEncoding])
        return VVTrackFailed;
    return (int)strlen(buffer);
}

extern "C" void VVEndTrackImport(void *handle) {
    VVTrackImport *request = (__bridge_transfer VVTrackImport *)handle;
    dispatch_async(dispatch_get_main_queue(), ^{ [request finish]; });
}
