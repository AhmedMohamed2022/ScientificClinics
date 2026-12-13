module.exports = {
    content: [
        './Pages/**/*.cshtml',
        './Views/**/*.cshtml',
        './wwwroot/js/**/*.js',
        "./node_modules/flowbite/**/*.js"
    ],
    theme: {
        screens: {
            xs: '240px',
            sm: '480px',
            md: '768px',
            lg: '976px',
            xl: '1440px',
        },
        extend: {},
    },
    plugins: [
        require('flowbite/plugin')

    ],
}