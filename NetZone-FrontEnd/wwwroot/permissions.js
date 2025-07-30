// Bind lại để giữ context đúng, tránh 'Illegal invocation'
const permQuery = navigator.permissions.query.bind(navigator.permissions);

// Ví dụ gọi ngay để debug
permQuery({ name: "notifications" })
    .then(res => console.log("Notification permission:", res.state))
    .catch(err => console.error("Permission error:", err));

// Export hàm cho Blazor JS interop
window.checkPermission = (name) => {
    return permQuery({ name })
        .then(res => res.state);
};
