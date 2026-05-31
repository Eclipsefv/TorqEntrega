package com.taller.torqappointments

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.activity.viewModels
import com.taller.torqappointments.ui.AppViewModel
import com.taller.torqappointments.ui.navigation.AppNavigation
import com.taller.torqappointments.ui.theme.TorqAppointmentsTheme

class MainActivity : ComponentActivity() {

    private val viewModel: AppViewModel by viewModels()

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        enableEdgeToEdge()
        setContent {
            TorqAppointmentsTheme {
                AppNavigation(viewModel = viewModel)
            }
        }
    }
}
